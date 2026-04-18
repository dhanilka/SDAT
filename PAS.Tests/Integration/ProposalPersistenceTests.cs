using Microsoft.EntityFrameworkCore;
using PAS.Tests.Helpers;
using PAS.Web.Models;
using PAS.Web.Models.Enums;

namespace PAS.Tests.Integration;

public class ProposalPersistenceTests
{
    [Fact]
    public async Task CanCreate_AndUpdateProposalStatus()
    {
        var dbName = nameof(CanCreate_AndUpdateProposalStatus);

        await using (var db = TestDbFactory.CreateInMemoryContext(dbName))
        {
            db.ResearchAreas.Add(new ResearchArea { Id = 1, Name = "Web Development" });
            db.Users.Add(new ApplicationUser { Id = "student", UserName = "student@test.local", Email = "student@test.local", FullName = "Student" });
            db.Users.Add(new ApplicationUser { Id = "supervisor", UserName = "super@test.local", Email = "super@test.local", FullName = "Supervisor" });

            db.ProjectProposals.Add(new ProjectProposal
            {
                Id = 8,
                Title = "Web App",
                Abstract = "A secure web app",
                TechnicalStack = "ASP.NET Core MVC",
                ResearchAreaId = 1,
                SubmittedById = "student",
                Status = ProposalStatus.Pending
            });
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbFactory.CreateInMemoryContext(dbName))
        {
            var proposal = await db.ProjectProposals.FirstAsync(x => x.Id == 8);
            proposal.Status = ProposalStatus.Matched;
            proposal.MatchedSupervisorId = "supervisor";
            await db.SaveChangesAsync();
        }

        await using (var db = TestDbFactory.CreateInMemoryContext(dbName))
        {
            var proposal = await db.ProjectProposals
                .AsNoTracking()
                .FirstAsync(x => x.Id == 8);

            Assert.Equal(ProposalStatus.Matched, proposal.Status);
            Assert.Equal("supervisor", proposal.MatchedSupervisorId);
        }
    }
}
