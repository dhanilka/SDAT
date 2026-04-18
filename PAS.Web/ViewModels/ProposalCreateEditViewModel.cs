using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PAS.Web.ViewModels;

public class ProposalCreateEditViewModel
{
    public int? Id { get; set; }

    [Required]
    [StringLength(150)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(2000)]
    public string Abstract { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Technical Stack")]
    [StringLength(200)]
    [RegularExpression(@"^[A-Za-z0-9+\-#,.()\s/]+$", ErrorMessage = "Use letters, numbers and common tech symbols only.")]
    public string TechnicalStack { get; set; } = string.Empty;

    [Required]
    [Display(Name = "Research Area")]
    [Range(1, int.MaxValue, ErrorMessage = "Select a valid research area.")]
    public int ResearchAreaId { get; set; }

    public IEnumerable<SelectListItem> ResearchAreas { get; set; } = Enumerable.Empty<SelectListItem>();
}
