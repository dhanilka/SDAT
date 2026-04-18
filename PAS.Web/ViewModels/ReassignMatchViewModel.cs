using Microsoft.AspNetCore.Mvc.Rendering;

namespace PAS.Web.ViewModels;

public class ReassignMatchViewModel
{
    public int ProposalId { get; set; }
    public string ProposalTitle { get; set; } = string.Empty;
    public string CurrentSupervisorName { get; set; } = string.Empty;
    public string? NewSupervisorId { get; set; }
    public IEnumerable<SelectListItem> Supervisors { get; set; } = Enumerable.Empty<SelectListItem>();
}
