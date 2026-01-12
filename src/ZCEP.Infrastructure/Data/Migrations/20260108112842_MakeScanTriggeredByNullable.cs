using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZCEP.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakeScanTriggeredByNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_scan_runs_users_TriggeredById",
                table: "scan_runs");

            migrationBuilder.AlterColumn<Guid>(
                name: "TriggeredById",
                table: "scan_runs",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateTable(
                name: "Settings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: false),
                    Category = table.Column<string>(type: "text", nullable: false),
                    Description = table.Column<string>(type: "text", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedBy = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Settings", x => x.Id);
                });

            migrationBuilder.AddForeignKey(
                name: "FK_scan_runs_users_TriggeredById",
                table: "scan_runs",
                column: "TriggeredById",
                principalTable: "users",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_scan_runs_users_TriggeredById",
                table: "scan_runs");

            migrationBuilder.DropTable(
                name: "Settings");

            migrationBuilder.AlterColumn<Guid>(
                name: "TriggeredById",
                table: "scan_runs",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_scan_runs_users_TriggeredById",
                table: "scan_runs",
                column: "TriggeredById",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
