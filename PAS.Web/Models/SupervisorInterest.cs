namespace PAS.Web.Models;

public class SupervisorInterest
{
    public int Id { get; set; }
    public int ProjectProposalId { get; set; }
    public string SupervisorId { get; set; } = string.Empty;
    public DateTime ExpressedAtUtc { get; set; } = DateTime.UtcNow;

    public ProjectProposal ProjectProposal { get; set; } = null!;
    public ApplicationUser Supervisor { get; set; } = null!;
}
