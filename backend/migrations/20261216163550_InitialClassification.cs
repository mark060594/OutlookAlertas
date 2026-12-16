using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OutlookAlertas.migrations
{
    /// <inheritdoc />
    public partial class InitialClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dbo");

            migrationBuilder.CreateTable(
                name: "ClassificationJobs",
                schema: "dbo",
                columns: table => new
                {
                    JobId = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MailboxType = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    MailboxId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MessageId = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false, collation: "Latin1_General_100_BIN2"),
                    CatalogId = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    CatalogVersion = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "varchar(20)", unicode: false, maxLength: 20, nullable: false, defaultValue: "pending"),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    AvailableAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    LeaseToken = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    LeaseExpiresAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true),
                    CategoryId = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    Decision = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    FinishedAtUtc = table.Column<DateTime>(type: "datetime2(3)", precision: 3, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassificationJobs", x => x.JobId);
                    table.UniqueConstraint("UQ_ClassificationJobs_Message", x => new { x.TenantId, x.MailboxType, x.MailboxId, x.MessageId });
                    table.CheckConstraint("CK_ClassificationJobs_Counts", "[CatalogVersion] > 0 AND [AttemptCount] >= 0");
                    table.CheckConstraint("CK_ClassificationJobs_Lifecycle", "([Status] = 'pending' AND [LeaseToken] IS NULL AND [LeaseExpiresAtUtc] IS NULL AND [FinishedAtUtc] IS NULL)\nOR ([Status] = 'running' AND [LeaseToken] IS NOT NULL AND [LeaseExpiresAtUtc] IS NOT NULL AND [FinishedAtUtc] IS NULL)\nOR ([Status] IN ('classified', 'review', 'failed') AND [LeaseToken] IS NULL AND [LeaseExpiresAtUtc] IS NULL AND [FinishedAtUtc] IS NOT NULL)");
                    table.CheckConstraint("CK_ClassificationJobs_MailboxType", "[MailboxType] IN ('individual', 'shared')");
                    table.CheckConstraint("CK_ClassificationJobs_Result", "([Status] = 'classified' AND [CategoryId] IS NOT NULL AND [Decision] IS NOT NULL)\nOR ([Status] = 'review' AND [CategoryId] IS NULL AND [Decision] IS NOT NULL)\nOR ([Status] IN ('pending', 'running', 'failed') AND [CategoryId] IS NULL AND [Decision] IS NULL)");
                    table.CheckConstraint("CK_ClassificationJobs_Status", "[Status] IN ('pending', 'running', 'classified', 'review', 'failed')");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ClassificationJobs_Lease",
                schema: "dbo",
                table: "ClassificationJobs",
                columns: new[] { "LeaseExpiresAtUtc", "JobId" },
                filter: "[Status] = 'running'");

            migrationBuilder.CreateIndex(
                name: "IX_ClassificationJobs_Pending",
                schema: "dbo",
                table: "ClassificationJobs",
                columns: new[] { "AvailableAtUtc", "JobId" },
                filter: "[Status] = 'pending'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ClassificationJobs",
                schema: "dbo");
        }
    }
}
