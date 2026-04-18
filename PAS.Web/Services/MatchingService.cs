using Microsoft.EntityFrameworkCore;
using PAS.Web.Data;
using PAS.Web.Models;
using PAS.Web.Models.Enums;
using PAS.Web.Services.Contracts;

namespace PAS.Web.Services;

public class MatchingService : IMatchingService
{
    private readonly ApplicationDbContext _dbContext;

    public MatchingService(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OperationResult> ExpressInterestAsync(int proposalId, string supervisorId)
    {
        var proposal = await _dbContext.ProjectProposals
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == proposalId);

        if (proposal is null)
        {
            return OperationResult.Failure("Project proposal not found.");
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            return OperationResult.Failure("Interest can only be expressed for pending proposals.");
        }

        var hasExpertise = await _dbContext.SupervisorExpertises.AnyAsync(
            x => x.SupervisorId == supervisorId && x.ResearchAreaId == proposal.ResearchAreaId);

        if (!hasExpertise)
        {
            return OperationResult.Failure("You can only express interest in proposals within your expertise areas.");
        }

        var exists = await _dbContext.SupervisorInterests.AnyAsync(
            x => x.ProjectProposalId == proposalId && x.SupervisorId == supervisorId);

        if (exists)
        {
            return OperationResult.Success("Interest already recorded.");
        }

        _dbContext.SupervisorInterests.Add(new SupervisorInterest
        {
            ProjectProposalId = proposalId,
            SupervisorId = supervisorId,
            ExpressedAtUtc = DateTime.UtcNow
        });

        await _dbContext.SaveChangesAsync();
        return OperationResult.Success("Interest recorded.");
    }

    public async Task<OperationResult> ConfirmMatchAsync(int proposalId, string supervisorId)
    {
        var proposal = await _dbContext.ProjectProposals
            .FirstOrDefaultAsync(x => x.Id == proposalId);

        if (proposal is null)
        {
            return OperationResult.Failure("Project proposal not found.");
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            return OperationResult.Failure("This proposal is no longer available for matching.");
        }

        var hasExpertise = await _dbContext.SupervisorExpertises.AnyAsync(
            x => x.SupervisorId == supervisorId && x.ResearchAreaId == proposal.ResearchAreaId);

        if (!hasExpertise)
        {
            return OperationResult.Failure("You can only confirm matches within your expertise areas.");
        }

        proposal.Status = ProposalStatus.Matched;
        proposal.MatchedSupervisorId = supervisorId;
        proposal.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        return OperationResult.Success("Match confirmed. Student and supervisor identities are now revealed.");
    }
}
