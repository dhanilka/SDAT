using PAS.Tests.Helpers;
using PAS.Web.Models;
using PAS.Web.Models.Enums;
using PAS.Web.Services;

namespace PAS.Tests.Unit;

public class MatchingServiceTests
{
    [Fact]
    public async Task ExpressInterestAsync_Fails_WhenSupervisorLacksExpertise()
    {
        await using var db = TestDbFactory.CreateInMemoryContext(nameof(ExpressInterestAsync_Fails_WhenSupervisorLacksExpertise));

        db.ResearchAreas.Add(new ResearchArea { Id = 1, Name = "AI" });
        db.ProjectProposals.Add(new ProjectProposal
        {
            Id = 1,
            Title = "Smart Tutor",
            Abstract = "AI tutor",
            TechnicalStack = "ASP.NET Core",
            ResearchAreaId = 1,
            SubmittedById = "student-1",
            Status = ProposalStatus.Pending
        });
        await db.SaveChangesAsync();

        var service = new MatchingService(db);

        var result = await service.ExpressInterestAsync(1, "supervisor-1");

        Assert.False(result.Succeeded);
        Assert.Contains("expertise", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ConfirmMatchAsync_SetsMatchedState_AndSupervisor()
    {
        await using var db = TestDbFactory.CreateInMemoryContext(nameof(ConfirmMatchAsync_SetsMatchedState_AndSupervisor));

        db.ResearchAreas.Add(new ResearchArea { Id = 2, Name = "Cloud" });
        db.ProjectProposals.Add(new ProjectProposal
        {
            Id = 99,
            Title = "Cloud Cost Optimizer",
            Abstract = "Optimize cloud spend",
            TechnicalStack = "C#, Azure",
            ResearchAreaId = 2,
            SubmittedById = "student-1",
            Status = ProposalStatus.Pending
        });
        db.SupervisorExpertises.Add(new SupervisorExpertise
        {
            SupervisorId = "supervisor-2",
            ResearchAreaId = 2
        });
        await db.SaveChangesAsync();

        var service = new MatchingService(db);

        var result = await service.ConfirmMatchAsync(99, "supervisor-2");

        Assert.True(result.Succeeded);

        var updated = await db.ProjectProposals.FindAsync(99);
        Assert.NotNull(updated);
        Assert.Equal(ProposalStatus.Matched, updated!.Status);
        Assert.Equal("supervisor-2", updated.MatchedSupervisorId);
    }
}
