namespace PAS.Web.Services.Contracts;

public interface IMatchingService
{
    Task<OperationResult> ExpressInterestAsync(int proposalId, string supervisorId);
    Task<OperationResult> ConfirmMatchAsync(int proposalId, string supervisorId);
}
