using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PAS.Web.Models;

namespace PAS.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<ProjectProposal> ProjectProposals => Set<ProjectProposal>();
    public DbSet<ResearchArea> ResearchAreas => Set<ResearchArea>();
    public DbSet<SupervisorExpertise> SupervisorExpertises => Set<SupervisorExpertise>();
    public DbSet<SupervisorInterest> SupervisorInterests => Set<SupervisorInterest>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<SupervisorExpertise>()
            .HasKey(x => new { x.SupervisorId, x.ResearchAreaId });

        builder.Entity<SupervisorExpertise>()
            .HasOne(x => x.Supervisor)
            .WithMany()
            .HasForeignKey(x => x.SupervisorId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SupervisorExpertise>()
            .HasOne(x => x.ResearchArea)
            .WithMany(x => x.SupervisorExpertises)
            .HasForeignKey(x => x.ResearchAreaId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ProjectProposal>()
            .HasOne(x => x.SubmittedBy)
            .WithMany()
            .HasForeignKey(x => x.SubmittedById)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProjectProposal>()
            .HasOne(x => x.MatchedSupervisor)
            .WithMany()
            .HasForeignKey(x => x.MatchedSupervisorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ProjectProposal>()
            .HasIndex(x => x.Title);

        builder.Entity<ResearchArea>()
            .HasIndex(x => x.Name)
            .IsUnique();

        builder.Entity<SupervisorInterest>()
            .HasIndex(x => new { x.ProjectProposalId, x.SupervisorId })
            .IsUnique();

        builder.Entity<SupervisorInterest>()
            .HasOne(x => x.ProjectProposal)
            .WithMany(x => x.Interests)
            .HasForeignKey(x => x.ProjectProposalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<SupervisorInterest>()
            .HasOne(x => x.Supervisor)
            .WithMany()
            .HasForeignKey(x => x.SupervisorId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
