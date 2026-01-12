using System;
using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZCEP.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:asset_type", "web,server,network,database")
                .Annotation("Npgsql:Enum:criticality_level", "critical,high,medium,low")
                .Annotation("Npgsql:Enum:environment_type", "prod,staging,test,dev")
                .Annotation("Npgsql:Enum:finding_severity", "critical,high,medium,low,info")
                .Annotation("Npgsql:Enum:finding_status", "new,triaged,assigned,in_progress,fixed,verified,false_positive")
                .Annotation("Npgsql:Enum:scan_status", "queued,running,completed,failed,cancelled")
                .Annotation("Npgsql:Enum:scan_trigger_type", "scheduled,manual,ci_cd")
                .Annotation("Npgsql:Enum:scanner_type", "zap,open_vas,nmap")
                .Annotation("Npgsql:Enum:user_role", "platform_admin,security_admin,system_owner,viewer");

            migrationBuilder.CreateTable(
                name: "users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Username = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Role = table.Column<int>(type: "integer", nullable: false),
                    Department = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    SsoId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: true),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    RefreshToken = table.Column<string>(type: "text", nullable: true),
                    RefreshTokenExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    LastLoginAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_users", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_logs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    EntityType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    EntityId = table.Column<Guid>(type: "uuid", nullable: true),
                    OldValues = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    NewValues = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    IpAddress = table.Column<IPAddress>(type: "inet", nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RequestId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_logs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_audit_logs_users_UserId",
                        column: x => x.UserId,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "scan_profiles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    ScannerType = table.Column<int>(type: "integer", nullable: false),
                    ScanPolicy = table.Column<JsonDocument>(type: "jsonb", nullable: false),
                    RateLimit = table.Column<int>(type: "integer", nullable: true),
                    MaxDurationMinutes = table.Column<int>(type: "integer", nullable: true),
                    AllowedTimeWindows = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    RequiresAuth = table.Column<bool>(type: "boolean", nullable: false),
                    AuthConfigId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scan_profiles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_scan_profiles_users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Hostname = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    IpAddress = table.Column<IPAddress>(type: "inet", nullable: true),
                    AssetType = table.Column<int>(type: "integer", nullable: false),
                    Environment = table.Column<int>(type: "integer", nullable: false),
                    OwnerUnit = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OwnerTeam = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    OwnerEmail = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    Criticality = table.Column<int>(type: "integer", nullable: false),
                    InternetExposed = table.Column<bool>(type: "boolean", nullable: false),
                    AuthRequired = table.Column<bool>(type: "boolean", nullable: false),
                    TechnologyStack = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    ScanProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    CmdbSyncId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastScanDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    NextScheduledScan = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assets_scan_profiles_ScanProfileId",
                        column: x => x.ScanProfileId,
                        principalTable: "scan_profiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_assets_users_CreatedById",
                        column: x => x.CreatedById,
                        principalTable: "users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "scan_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScanName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ScannerType = table.Column<int>(type: "integer", nullable: false),
                    ScanProfileId = table.Column<Guid>(type: "uuid", nullable: true),
                    TriggerType = table.Column<int>(type: "integer", nullable: false),
                    TriggeredById = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    TargetCount = table.Column<int>(type: "integer", nullable: false),
                    FindingCount = table.Column<int>(type: "integer", nullable: false),
                    NewFindingCount = table.Column<int>(type: "integer", nullable: false),
                    ErrorMessage = table.Column<string>(type: "text", nullable: true),
                    RawOutputPath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RunnerNode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scan_runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_scan_runs_scan_profiles_ScanProfileId",
                        column: x => x.ScanProfileId,
                        principalTable: "scan_profiles",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_scan_runs_users_TriggeredById",
                        column: x => x.TriggeredById,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "findings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FindingHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ScanRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    ScannerType = table.Column<int>(type: "integer", nullable: false),
                    VulnerabilityId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Title = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    Endpoint = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Parameter = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Method = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    Severity = table.Column<int>(type: "integer", nullable: false),
                    CvssScore = table.Column<decimal>(type: "numeric(3,1)", precision: 3, scale: 1, nullable: true),
                    CvssVector = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RiskScore = table.Column<decimal>(type: "numeric(4,1)", precision: 4, scale: 1, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    FirstSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    LastSeenAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    OccurrenceCount = table.Column<int>(type: "integer", nullable: false),
                    RemediationHint = table.Column<string>(type: "text", nullable: true),
                    AiAnalysis = table.Column<JsonDocument>(type: "jsonb", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_findings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_findings_assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_findings_scan_runs_ScanRunId",
                        column: x => x.ScanRunId,
                        principalTable: "scan_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "scan_targets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ScanRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    TargetUrl = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    FindingCount = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_scan_targets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_scan_targets_assets_AssetId",
                        column: x => x.AssetId,
                        principalTable: "assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_scan_targets_scan_runs_ScanRunId",
                        column: x => x.ScanRunId,
                        principalTable: "scan_runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assets_CreatedById",
                table: "assets",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_assets_Criticality",
                table: "assets",
                column: "Criticality");

            migrationBuilder.CreateIndex(
                name: "IX_assets_Environment",
                table: "assets",
                column: "Environment");

            migrationBuilder.CreateIndex(
                name: "IX_assets_Hostname",
                table: "assets",
                column: "Hostname");

            migrationBuilder.CreateIndex(
                name: "IX_assets_IsActive",
                table: "assets",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_assets_OwnerEmail",
                table: "assets",
                column: "OwnerEmail");

            migrationBuilder.CreateIndex(
                name: "IX_assets_ScanProfileId",
                table: "assets",
                column: "ScanProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_Action",
                table: "audit_logs",
                column: "Action");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_CreatedAt",
                table: "audit_logs",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_EntityType_EntityId",
                table: "audit_logs",
                columns: new[] { "EntityType", "EntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_logs_UserId",
                table: "audit_logs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_findings_AssetId",
                table: "findings",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_findings_FindingHash",
                table: "findings",
                column: "FindingHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_findings_FirstSeenAt",
                table: "findings",
                column: "FirstSeenAt");

            migrationBuilder.CreateIndex(
                name: "IX_findings_RiskScore",
                table: "findings",
                column: "RiskScore");

            migrationBuilder.CreateIndex(
                name: "IX_findings_ScanRunId",
                table: "findings",
                column: "ScanRunId");

            migrationBuilder.CreateIndex(
                name: "IX_findings_Severity",
                table: "findings",
                column: "Severity");

            migrationBuilder.CreateIndex(
                name: "IX_findings_Status",
                table: "findings",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_findings_VulnerabilityId",
                table: "findings",
                column: "VulnerabilityId");

            migrationBuilder.CreateIndex(
                name: "IX_scan_profiles_CreatedById",
                table: "scan_profiles",
                column: "CreatedById");

            migrationBuilder.CreateIndex(
                name: "IX_scan_profiles_Name",
                table: "scan_profiles",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_scan_profiles_ScannerType",
                table: "scan_profiles",
                column: "ScannerType");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_ScannerType",
                table: "scan_runs",
                column: "ScannerType");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_ScanProfileId",
                table: "scan_runs",
                column: "ScanProfileId");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_StartedAt",
                table: "scan_runs",
                column: "StartedAt");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_Status",
                table: "scan_runs",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_TriggeredById",
                table: "scan_runs",
                column: "TriggeredById");

            migrationBuilder.CreateIndex(
                name: "IX_scan_targets_AssetId",
                table: "scan_targets",
                column: "AssetId");

            migrationBuilder.CreateIndex(
                name: "IX_scan_targets_ScanRunId_AssetId",
                table: "scan_targets",
                columns: new[] { "ScanRunId", "AssetId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_Email",
                table: "users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_Role",
                table: "users",
                column: "Role");

            migrationBuilder.CreateIndex(
                name: "IX_users_SsoId",
                table: "users",
                column: "SsoId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_users_Username",
                table: "users",
                column: "Username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "audit_logs");

            migrationBuilder.DropTable(
                name: "findings");

            migrationBuilder.DropTable(
                name: "scan_targets");

            migrationBuilder.DropTable(
                name: "assets");

            migrationBuilder.DropTable(
                name: "scan_runs");

            migrationBuilder.DropTable(
                name: "scan_profiles");

            migrationBuilder.DropTable(
                name: "users");
        }
    }
}
