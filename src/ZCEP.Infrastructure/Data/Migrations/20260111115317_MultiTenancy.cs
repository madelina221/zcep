using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZCEP.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MultiTenancy : Migration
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
                .Annotation("Npgsql:Enum:subscription_status", "trialing,active,past_due,cancelled,expired")
                .Annotation("Npgsql:Enum:tenant_plan", "free,starter,pro,enterprise")
                .Annotation("Npgsql:Enum:tenant_status", "trial,active,suspended,cancelled")
                .Annotation("Npgsql:Enum:user_role", "platform_admin,security_admin,system_owner,viewer")
                .OldAnnotation("Npgsql:Enum:asset_type", "web,server,network,database")
                .OldAnnotation("Npgsql:Enum:criticality_level", "critical,high,medium,low")
                .OldAnnotation("Npgsql:Enum:environment_type", "prod,staging,test,dev")
                .OldAnnotation("Npgsql:Enum:finding_severity", "critical,high,medium,low,info")
                .OldAnnotation("Npgsql:Enum:finding_status", "new,triaged,assigned,in_progress,fixed,verified,false_positive")
                .OldAnnotation("Npgsql:Enum:scan_status", "queued,running,completed,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:scan_trigger_type", "scheduled,manual,ci_cd")
                .OldAnnotation("Npgsql:Enum:scanner_type", "zap,open_vas,nmap")
                .OldAnnotation("Npgsql:Enum:user_role", "platform_admin,security_admin,system_owner,viewer");

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "users",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "scan_runs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "scan_profiles",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "findings",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "assets",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "Tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Subdomain = table.Column<string>(type: "text", nullable: false),
                    CustomDomain = table.Column<string>(type: "text", nullable: true),
                    LogoUrl = table.Column<string>(type: "text", nullable: true),
                    PrimaryColor = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Plan = table.Column<int>(type: "integer", nullable: false),
                    TrialEndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    MaxAssets = table.Column<int>(type: "integer", nullable: false),
                    MaxScansPerMonth = table.Column<int>(type: "integer", nullable: false),
                    MaxUsers = table.Column<int>(type: "integer", nullable: false),
                    BillingEmail = table.Column<string>(type: "text", nullable: true),
                    ExternalCustomerId = table.Column<string>(type: "text", nullable: true),
                    Timezone = table.Column<string>(type: "text", nullable: false),
                    DataIsolationEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tenants", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    TenantId = table.Column<Guid>(type: "uuid", nullable: false),
                    Plan = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CurrentPeriodStart = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CurrentPeriodEnd = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ExternalSubscriptionId = table.Column<string>(type: "text", nullable: true),
                    PriceInCents = table.Column<int>(type: "integer", nullable: false),
                    Currency = table.Column<string>(type: "text", nullable: false),
                    TrialEndsAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    AutoRenew = table.Column<bool>(type: "boolean", nullable: false),
                    CancelledAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CancellationReason = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subscriptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Subscriptions_Tenants_TenantId",
                        column: x => x.TenantId,
                        principalTable: "Tenants",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_users_TenantId",
                table: "users",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_scan_runs_TenantId",
                table: "scan_runs",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_scan_profiles_TenantId",
                table: "scan_profiles",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_findings_TenantId",
                table: "findings",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_assets_TenantId",
                table: "assets",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Subscriptions_TenantId",
                table: "Subscriptions",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_CustomDomain",
                table: "Tenants",
                column: "CustomDomain",
                unique: true,
                filter: "\"CustomDomain\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Tenants_Subdomain",
                table: "Tenants",
                column: "Subdomain",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_assets_Tenants_TenantId",
                table: "assets",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_findings_Tenants_TenantId",
                table: "findings",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_scan_profiles_Tenants_TenantId",
                table: "scan_profiles",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_scan_runs_Tenants_TenantId",
                table: "scan_runs",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_users_Tenants_TenantId",
                table: "users",
                column: "TenantId",
                principalTable: "Tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_assets_Tenants_TenantId",
                table: "assets");

            migrationBuilder.DropForeignKey(
                name: "FK_findings_Tenants_TenantId",
                table: "findings");

            migrationBuilder.DropForeignKey(
                name: "FK_scan_profiles_Tenants_TenantId",
                table: "scan_profiles");

            migrationBuilder.DropForeignKey(
                name: "FK_scan_runs_Tenants_TenantId",
                table: "scan_runs");

            migrationBuilder.DropForeignKey(
                name: "FK_users_Tenants_TenantId",
                table: "users");

            migrationBuilder.DropTable(
                name: "Subscriptions");

            migrationBuilder.DropTable(
                name: "Tenants");

            migrationBuilder.DropIndex(
                name: "IX_users_TenantId",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_scan_runs_TenantId",
                table: "scan_runs");

            migrationBuilder.DropIndex(
                name: "IX_scan_profiles_TenantId",
                table: "scan_profiles");

            migrationBuilder.DropIndex(
                name: "IX_findings_TenantId",
                table: "findings");

            migrationBuilder.DropIndex(
                name: "IX_assets_TenantId",
                table: "assets");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "scan_runs");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "scan_profiles");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "findings");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "assets");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:asset_type", "web,server,network,database")
                .Annotation("Npgsql:Enum:criticality_level", "critical,high,medium,low")
                .Annotation("Npgsql:Enum:environment_type", "prod,staging,test,dev")
                .Annotation("Npgsql:Enum:finding_severity", "critical,high,medium,low,info")
                .Annotation("Npgsql:Enum:finding_status", "new,triaged,assigned,in_progress,fixed,verified,false_positive")
                .Annotation("Npgsql:Enum:scan_status", "queued,running,completed,failed,cancelled")
                .Annotation("Npgsql:Enum:scan_trigger_type", "scheduled,manual,ci_cd")
                .Annotation("Npgsql:Enum:scanner_type", "zap,open_vas,nmap")
                .Annotation("Npgsql:Enum:user_role", "platform_admin,security_admin,system_owner,viewer")
                .OldAnnotation("Npgsql:Enum:asset_type", "web,server,network,database")
                .OldAnnotation("Npgsql:Enum:criticality_level", "critical,high,medium,low")
                .OldAnnotation("Npgsql:Enum:environment_type", "prod,staging,test,dev")
                .OldAnnotation("Npgsql:Enum:finding_severity", "critical,high,medium,low,info")
                .OldAnnotation("Npgsql:Enum:finding_status", "new,triaged,assigned,in_progress,fixed,verified,false_positive")
                .OldAnnotation("Npgsql:Enum:scan_status", "queued,running,completed,failed,cancelled")
                .OldAnnotation("Npgsql:Enum:scan_trigger_type", "scheduled,manual,ci_cd")
                .OldAnnotation("Npgsql:Enum:scanner_type", "zap,open_vas,nmap")
                .OldAnnotation("Npgsql:Enum:subscription_status", "trialing,active,past_due,cancelled,expired")
                .OldAnnotation("Npgsql:Enum:tenant_plan", "free,starter,pro,enterprise")
                .OldAnnotation("Npgsql:Enum:tenant_status", "trial,active,suspended,cancelled")
                .OldAnnotation("Npgsql:Enum:user_role", "platform_admin,security_admin,system_owner,viewer");
        }
    }
}
