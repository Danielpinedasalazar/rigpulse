using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace RigPulse.Data.Migrations
{
    /// <inheritdoc />
    // This migration records the first schema change.
    // The companion Designer file supplies the other part of this class.
    // Up describes installation and Down describes rollback.
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ------------------------------------------------------------
            // STEP 1: Create equipment, runs, readings and alerts in dependency order.
            // ------------------------------------------------------------

            // Create parents before children.
            // The columns lambda describes SQL types and nullability.
            // IdentityByDefault lets PostgreSQL generate an integer key when an insert omits it.
            migrationBuilder.CreateTable(
                name: "Equipments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Type = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipments", x => x.Id);
                });

            // Runs uses a UUID key supplied by the API.
            // Its required equipment key points to Equipments.Id.
            // Cascade means deleting a parent also deletes its dependent rows.
            migrationBuilder.CreateTable(
                name: "Runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EquipmentId = table.Column<int>(type: "integer", nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Runs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Runs_Equipments_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Each reading gets a generated bigint key.
            // Its RunId must match an existing run.
            // The five double precision columns hold one sample together.
            migrationBuilder.CreateTable(
                name: "Readings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    Timestamp = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Rpm = table.Column<double>(type: "double precision", nullable: false),
                    Torque = table.Column<double>(type: "double precision", nullable: false),
                    WeightOnBit = table.Column<double>(type: "double precision", nullable: false),
                    Vibration = table.Column<double>(type: "double precision", nullable: false),
                    Temperature = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Readings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Readings_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Each alert references both its run and its triggering reading.
            // Severity is stored as an integer and Acknowledged as a boolean.
            migrationBuilder.CreateTable(
                name: "Alerts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RunId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReadingId = table.Column<long>(type: "bigint", nullable: false),
                    Metric = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<double>(type: "double precision", nullable: false),
                    Score = table.Column<double>(type: "double precision", nullable: false),
                    Severity = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Acknowledged = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Alerts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Alerts_Readings_ReadingId",
                        column: x => x.ReadingId,
                        principalTable: "Readings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Alerts_Runs_RunId",
                        column: x => x.RunId,
                        principalTable: "Runs",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // ------------------------------------------------------------
            // STEP 2: Insert the initial inventory.
            // ------------------------------------------------------------

            // Each row of this rectangular array supplies Id, Name and Type in the declared column
            // order.
            migrationBuilder.InsertData(
                table: "Equipments",
                columns: new[] { "Id", "Name", "Type" },
                values: new object[,]
                {
                    { 1, "Rig Alpha", "Top drive" },
                    { 2, "Rig Bravo", "Mud pump" },
                    { 3, "Rig Charlie", "Draw works" }
                });

            // ------------------------------------------------------------
            // STEP 3: Add indexes to enforce uniqueness and support queries.
            // ------------------------------------------------------------

            // Only the first index below is unique.
            // The remaining indexes help find related rows without forbidding repeated keys.
            migrationBuilder.CreateIndex(
                name: "IX_Alerts_ReadingId_Metric",
                table: "Alerts",
                columns: new[] { "ReadingId", "Metric" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Alerts_RunId",
                table: "Alerts",
                column: "RunId");

            migrationBuilder.CreateIndex(
                name: "IX_Readings_RunId_Timestamp",
                table: "Readings",
                columns: new[] { "RunId", "Timestamp" });

            migrationBuilder.CreateIndex(
                name: "IX_Runs_EquipmentId",
                table: "Runs",
                column: "EquipmentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ------------------------------------------------------------
            // STEP 4: Remove dependent tables first during rollback.
            // ------------------------------------------------------------

            // Rollback drops children first to respect foreign keys.
            // Dropping these tables also removes their data.
            migrationBuilder.DropTable(
                name: "Alerts");

            migrationBuilder.DropTable(
                name: "Readings");

            migrationBuilder.DropTable(
                name: "Runs");

            migrationBuilder.DropTable(
                name: "Equipments");
        }
    }
}
