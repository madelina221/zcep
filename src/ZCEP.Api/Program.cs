using System.Text;
using Hangfire;
using Hangfire.PostgreSql;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using ZCEP.Api;
using ZCEP.Api.Middleware;
using ZCEP.Api.BackgroundServices;
using ZCEP.Infrastructure;
using ZCEP.Infrastructure.Data;
using ZCEP.Infrastructure.Services;

var builder = WebApplication.CreateBuilder(args);

// Serilog
builder.Host.UseSerilog((context, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithProperty("Application", "Z-CEP");
});

// Add services
builder.Services.AddControllers()
    .AddJsonOptions(options => 
    {
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    });
builder.Services.AddEndpointsApiExplorer();

// Swagger with JWT support
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() 
    { 
        Title = "Z-CEP API", 
        Version = "v1",
        Description = "Zorlu Continuous Exposure Platform API"
    });
    
    // JWT auth in Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token.",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

// JWT Authentication
var jwtSecret = builder.Configuration["JWT:Secret"] ?? "Z-CEP-SuperSecretKey-ChangeInProduction-2024!";
var jwtKey = Encoding.UTF8.GetBytes(jwtSecret);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Set true in production
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(jwtKey),
        ValidateIssuer = true,
        ValidIssuer = builder.Configuration["JWT:Issuer"] ?? "Z-CEP",
        ValidateAudience = true,
        ValidAudience = builder.Configuration["JWT:Audience"] ?? "Z-CEP-API",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("OperatorOrAdmin", policy => policy.RequireRole("Admin", "Operator"));
});

// Infrastructure (DbContext, Services)
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHostedService<ScanScheduleInitializer>();

// Hangfire
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options =>
        options.UseNpgsqlConnection(builder.Configuration.GetConnectionString("DefaultConnection"))));

builder.Services.AddHangfireServer(options =>
{
    options.WorkerCount = 3;
    options.Queues = new[] { "critical", "default", "low" };
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Z-CEP API v1");
        c.RoutePrefix = string.Empty;
    });
}

app.UseSerilogRequestLogging();
app.UseCors("AllowAll");
    // app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Multi-tenancy middleware
app.UseTenantMiddleware();

// Rate limiting middleware
app.UseRateLimiting();

// Hangfire Dashboard (secured)
app.MapHangfireDashboard("/hangfire", new DashboardOptions
{
    Authorization = new[] { new HangfireAuthorizationFilter() }
});

app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => new 
{ 
    Status = "healthy", 
    Timestamp = DateTime.UtcNow,
    Version = "1.0.0"
});

Log.Information("Z-CEP API starting...");

// Apply pending migrations and seed database
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ZCepDbContext>();
        await context.Database.MigrateAsync();
        Log.Information("Database migrations applied successfully");

        var seeder = services.GetRequiredService<IDbSeederService>();
        await seeder.SeedAsync();
        Log.Information("Database seeding completed");
    }
    catch (Exception ex)
    {
        Log.Error(ex, "An error occurred while migrating/seeding the database");
    }
    
    // Cleanup stuck scans from previous runs
    try
    {
        var context = services.GetRequiredService<ZCepDbContext>();
        var stuckScans = await context.ScanRuns
            .Where(s => s.Status == ZCEP.Domain.Enums.ScanStatus.Running)
            .ToListAsync();
        
        if (stuckScans.Any())
        {
            foreach (var scan in stuckScans)
            {
                scan.Status = ZCEP.Domain.Enums.ScanStatus.Failed;
                scan.ErrorMessage = "Scan interrupted due to API restart";
                scan.CompletedAt = DateTime.UtcNow;
            }
            
            var stuckTargets = await context.ScanTargets
                .Where(t => t.Status == ZCEP.Domain.Enums.ScanStatus.Running)
                .ToListAsync();
            
            foreach (var target in stuckTargets)
            {
                target.Status = ZCEP.Domain.Enums.ScanStatus.Failed;
                target.CompletedAt = DateTime.UtcNow;
            }
            
            await context.SaveChangesAsync();
            Log.Warning("Cleaned up {Count} stuck scans from previous run", stuckScans.Count);
        }
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Failed to cleanup stuck scans");
    }
}

app.Run();
