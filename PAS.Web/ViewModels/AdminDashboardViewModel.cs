namespace PAS.Web.ViewModels;

public class AdminDashboardViewModel
{
    public List<ProposalListItemViewModel> Matches { get; set; } = [];
    public List<ResearchAreaItemViewModel> ResearchAreas { get; set; } = [];
}

public class ResearchAreaItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
