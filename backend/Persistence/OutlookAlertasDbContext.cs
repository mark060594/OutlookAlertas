using Microsoft.EntityFrameworkCore;

namespace OutlookAlertas.Data;

public sealed class OutlookAlertasDbContext(DbContextOptions<OutlookAlertasDbContext> options) : DbContext(options)
{
    public DbSet<ClassificationJob> ClassificationJobs => Set<ClassificationJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var job = modelBuilder.Entity<ClassificationJob>();
        job.ToTable("ClassificationJobs", "dbo", table =>
        {
            table.HasCheckConstraint("CK_ClassificationJobs_MailboxType", "[MailboxType] IN ('individual', 'shared')");
            table.HasCheckConstraint("CK_ClassificationJobs_Status", "[Status] IN ('pending', 'running', 'classified', 'review', 'failed')");
            table.HasCheckConstraint("CK_ClassificationJobs_Counts", "[CatalogVersion] > 0 AND [AttemptCount] >= 0");
            table.HasCheckConstraint("CK_ClassificationJobs_Lifecycle", """
                ([Status] = 'pending' AND [LeaseToken] IS NULL AND [LeaseExpiresAtUtc] IS NULL AND [FinishedAtUtc] IS NULL)
                OR ([Status] = 'running' AND [LeaseToken] IS NOT NULL AND [LeaseExpiresAtUtc] IS NOT NULL AND [FinishedAtUtc] IS NULL)
                OR ([Status] IN ('classified', 'review', 'failed') AND [LeaseToken] IS NULL AND [LeaseExpiresAtUtc] IS NULL AND [FinishedAtUtc] IS NOT NULL)
                """);
            table.HasCheckConstraint("CK_ClassificationJobs_Result", """
                ([Status] = 'classified' AND [CategoryId] IS NOT NULL AND [Decision] IS NOT NULL)
                OR ([Status] = 'review' AND [CategoryId] IS NULL AND [Decision] IS NOT NULL)
                OR ([Status] IN ('pending', 'running', 'failed') AND [CategoryId] IS NULL AND [Decision] IS NULL)
                """);
        });

        var simulated = modelBuilder.Entity<SimulatedClassificationMessage>();
        simulated.ToTable("SimulatedClassificationMessages", "dbo");
        simulated.HasKey(message => message.JobId);
        simulated.Property(message => message.Subject).HasMaxLength(500);
        job.HasOne(item => item.SimulatedMessage).WithOne()
            .HasForeignKey<SimulatedClassificationMessage>(message => message.JobId)
            .OnDelete(DeleteBehavior.Cascade);

        job.HasKey(item => item.JobId);
        job.Property(item => item.MailboxType).HasMaxLength(10).IsUnicode(false);
        job.Property(item => item.MessageId).HasMaxLength(512).UseCollation("Latin1_General_100_BIN2");
        job.Property(item => item.ConversationId).HasMaxLength(512).UseCollation("Latin1_General_100_BIN2");
        job.Property(item => item.CatalogId).HasMaxLength(100).IsUnicode(false);
        job.Property(item => item.Status).HasMaxLength(20).IsUnicode(false).HasDefaultValue("pending");
        job.Property(item => item.AttemptCount).HasDefaultValue(0);
        job.Property(item => item.CategoryId).HasMaxLength(100).IsUnicode(false);
        job.Property(item => item.Decision).HasMaxLength(100).IsUnicode(false);
        job.Property(item => item.CreatedAtUtc).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        job.Property(item => item.AvailableAtUtc).HasPrecision(3).HasDefaultValueSql("SYSUTCDATETIME()");
        job.Property(item => item.LeaseExpiresAtUtc).HasPrecision(3);
        job.Property(item => item.FinishedAtUtc).HasPrecision(3);

        job.HasAlternateKey(item => new { item.TenantId, item.MailboxType, item.MailboxId, item.MessageId })
            .HasName("UQ_ClassificationJobs_Message");
        job.HasIndex(item => new { item.AvailableAtUtc, item.JobId })
            .HasDatabaseName("IX_ClassificationJobs_Pending").HasFilter("[Status] = 'pending'");
        job.HasIndex(item => new { item.LeaseExpiresAtUtc, item.JobId })
            .HasDatabaseName("IX_ClassificationJobs_Lease").HasFilter("[Status] = 'running'");
    }
}
