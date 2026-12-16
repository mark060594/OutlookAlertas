using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutlookAlertas.migrations
{
    /// <inheritdoc />
    public partial class AddClassificationConversationReference : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ConversationId",
                schema: "dbo",
                table: "ClassificationJobs",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true,
                collation: "Latin1_General_100_BIN2");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConversationId",
                schema: "dbo",
                table: "ClassificationJobs");
        }
    }
}
