using System.ComponentModel.DataAnnotations;

namespace PAS.Web.ViewModels;

public class UserCreateViewModel
{
    [Required]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    [DataType(DataType.Password)]
    [StringLength(100, MinimumLength = 8)]
    public string Password { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = "Student";

    public IEnumerable<string> AvailableRoles { get; set; } = ["Student", "Supervisor", "Admin", "WebMaster"];
}
