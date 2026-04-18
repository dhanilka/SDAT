namespace PAS.Web.ViewModels;

public class ProposalListItemViewModel
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Abstract { get; set; } = string.Empty;
    public string TechnicalStack { get; set; } = string.Empty;
    public string ResearchArea { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? StudentName { get; set; }
    public string? StudentEmail { get; set; }
    public string? SupervisorName { get; set; }
    public string? SupervisorEmail { get; set; }
    public bool CanEdit { get; set; }
    public bool CanWithdraw { get; set; }
    public bool CanExpressInterest { get; set; }
    public bool CanConfirmMatch { get; set; }
}
