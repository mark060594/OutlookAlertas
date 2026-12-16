using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutlookAlertas.migrations
{
    /// <inheritdoc />
    public partial class AddSimulatedClassificationMessages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SimulatedClassificationMessages",
                schema: "dbo",
                columns: table => new
                {
                    JobId = table.Column<long>(type: "bigint", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PreviousMessagesJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SimulatedClassificationMessages", x => x.JobId);
                    table.ForeignKey(
                        name: "FK_SimulatedClassificationMessages_ClassificationJobs_JobId",
                        column: x => x.JobId,
                        principalSchema: "dbo",
                        principalTable: "ClassificationJobs",
                        principalColumn: "JobId",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SimulatedClassificationMessages",
                schema: "dbo");
        }
    }
}
