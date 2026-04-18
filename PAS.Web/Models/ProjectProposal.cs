using System.ComponentModel.DataAnnotations;
using PAS.Web.Models.Enums;

namespace PAS.Web.Models;

public class ProjectProposal
{
    public int Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Abstract { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string TechnicalStack { get; set; } = string.Empty;

    public int ResearchAreaId { get; set; }

    [Required]
    public string SubmittedById { get; set; } = string.Empty;

    public string? MatchedSupervisorId { get; set; }

    public ProposalStatus Status { get; set; } = ProposalStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    public ResearchArea ResearchArea { get; set; } = null!;
    public ApplicationUser SubmittedBy { get; set; } = null!;
    public ApplicationUser? MatchedSupervisor { get; set; }
    public ICollection<SupervisorInterest> Interests { get; set; } = new List<SupervisorInterest>();
}
