using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ResumeJobMatcher.Models;

namespace ResumeJobMatcher.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<JobDescription> JobDescriptions => Set<JobDescription>();
    public DbSet<Resume> Resumes => Set<Resume>();
    public DbSet<MatchResult> MatchResults => Set<MatchResult>();
    public DbSet<ImprovementReport> ImprovementReports => Set<ImprovementReport>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<ApplicationUser>().Property(u => u.FullName).HasMaxLength(100);

        b.Entity<Resume>()
            .HasOne(r => r.Owner).WithMany().HasForeignKey(r => r.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        // One result per resume/job pair; re-running matching updates the row.
        b.Entity<MatchResult>().HasIndex(m => new { m.ResumeId, m.JobDescriptionId }).IsUnique();
        b.Entity<MatchResult>()
            .HasOne(m => m.Resume).WithMany(r => r.MatchResults).HasForeignKey(m => m.ResumeId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<MatchResult>()
            .HasOne(m => m.JobDescription).WithMany(j => j.MatchResults).HasForeignKey(m => m.JobDescriptionId)
            .OnDelete(DeleteBehavior.Cascade);

        // SQL Server forbids multiple cascade paths, so Owner -> Report is restricted.
        b.Entity<ImprovementReport>()
            .HasOne<ApplicationUser>().WithMany().HasForeignKey(r => r.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);
        b.Entity<ImprovementReport>()
            .HasOne(r => r.Resume).WithMany().HasForeignKey(r => r.ResumeId)
            .OnDelete(DeleteBehavior.Cascade);
        b.Entity<ImprovementReport>()
            .HasOne(r => r.JobDescription).WithMany().HasForeignKey(r => r.JobDescriptionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
