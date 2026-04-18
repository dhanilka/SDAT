namespace PAS.Web.Models;

public class SupervisorExpertise
{
    public string SupervisorId { get; set; } = string.Empty;
    public int ResearchAreaId { get; set; }

    public ApplicationUser Supervisor { get; set; } = null!;
    public ResearchArea ResearchArea { get; set; } = null!;
}
