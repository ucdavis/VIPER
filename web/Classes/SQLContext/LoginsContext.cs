using Microsoft.EntityFrameworkCore;
using Viper.Models.Logins;

namespace Viper.Classes.SQLContext;

/// <summary>
/// Context for read-only access to the Logins database.
/// </summary>
public class LoginsContext : DbContext
{
    public LoginsContext(DbContextOptions<LoginsContext> options) : base(options)
    {
    }

    public virtual DbSet<AppsApprover> AppsApprovers { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<AppsApprover>(entity =>
        {
            entity.HasKey(e => e.RecordId);
            entity.ToTable("AppsApprovers", schema: "dbo");

            entity.Property(e => e.RecordId).HasColumnName("approver_recordID");
            entity.Property(e => e.AppId).HasColumnName("approver_appID");
            entity.Property(e => e.MothraId).HasColumnName("approver_ucdPersonUUID").IsUnicode(false);
            entity.Property(e => e.DeptCode).HasColumnName("approver_deptCode").IsUnicode(false);
        });
    }
}
