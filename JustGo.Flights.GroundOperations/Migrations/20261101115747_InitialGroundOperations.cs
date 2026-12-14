using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JustGo.Flights.GroundOperations.Migrations
{
    /// <inheritdoc />
    public partial class InitialGroundOperations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "groundoperations");

            migrationBuilder.CreateTable(
                name: "Flights",
                schema: "groundoperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FlightNumber = table.Column<string>(type: "text", nullable: true),
                    Origin = table.Column<string>(type: "text", nullable: true),
                    Destination = table.Column<string>(type: "text", nullable: true),
                    Gate = table.Column<string>(type: "text", nullable: true),
                    DepartureUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Status = table.Column<string>(type: "text", nullable: false),
                    CrewAccessOpen = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Flights", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TurnaroundTasks",
                schema: "groundoperations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FlightId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    ScheduledUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TurnaroundTasks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TurnaroundTasks_Flights_FlightId",
                        column: x => x.FlightId,
                        principalSchema: "groundoperations",
                        principalTable: "Flights",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TurnaroundTasks_FlightId_Name",
                schema: "groundoperations",
                table: "TurnaroundTasks",
                columns: new[] { "FlightId", "Name" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TurnaroundTasks",
                schema: "groundoperations");

            migrationBuilder.DropTable(
                name: "Flights",
                schema: "groundoperations");
        }
    }
}
