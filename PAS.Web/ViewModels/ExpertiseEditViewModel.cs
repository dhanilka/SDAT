namespace PAS.Web.ViewModels;

public class ExpertiseEditViewModel
{
    public List<ResearchAreaCheckboxViewModel> Areas { get; set; } = [];
}

public class ResearchAreaCheckboxViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool Selected { get; set; }
}
