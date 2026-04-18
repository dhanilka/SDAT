using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PAS.Web.Data;
using PAS.Web.Models;
using PAS.Web.Models.Enums;
using PAS.Web.ViewModels;

namespace PAS.Web.Controllers;

[Authorize(Roles = "Admin,WebMaster")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<IActionResult> Dashboard()
    {
        var matches = await _dbContext.ProjectProposals
            .AsNoTracking()
            .Where(x => x.Status == ProposalStatus.Matched)
            .Include(x => x.SubmittedBy)
            .Include(x => x.MatchedSupervisor)
            .Include(x => x.ResearchArea)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .Select(x => new ProposalListItemViewModel
            {
                Id = x.Id,
                Title = x.Title,
                ResearchArea = x.ResearchArea.Name,
                Status = x.Status.ToString(),
                StudentName = x.SubmittedBy.FullName,
                StudentEmail = x.SubmittedBy.Email,
                SupervisorName = x.MatchedSupervisor != null ? x.MatchedSupervisor.FullName : null,
                SupervisorEmail = x.MatchedSupervisor != null ? x.MatchedSupervisor.Email : null
            })
            .ToListAsync();

        var areas = await _dbContext.ResearchAreas
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new ResearchAreaItemViewModel { Id = x.Id, Name = x.Name })
            .ToListAsync();

        return View(new AdminDashboardViewModel
        {
            Matches = matches,
            ResearchAreas = areas
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddResearchArea(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["StatusMessage"] = "Research area name is required.";
            return RedirectToAction(nameof(Dashboard));
        }

        var normalizedName = name.Trim();
        var exists = await _dbContext.ResearchAreas.AnyAsync(x => x.Name == normalizedName);
        if (exists)
        {
            TempData["StatusMessage"] = "Research area already exists.";
            return RedirectToAction(nameof(Dashboard));
        }

        _dbContext.ResearchAreas.Add(new ResearchArea { Name = normalizedName });
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Research area added.";
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteResearchArea(int id)
    {
        var area = await _dbContext.ResearchAreas.FindAsync(id);
        if (area is null)
        {
            return NotFound();
        }

        var inUse = await _dbContext.ProjectProposals.AnyAsync(x => x.ResearchAreaId == id) ||
                    await _dbContext.SupervisorExpertises.AnyAsync(x => x.ResearchAreaId == id);

        if (inUse)
        {
            TempData["StatusMessage"] = "Cannot delete a research area that is already in use.";
            return RedirectToAction(nameof(Dashboard));
        }

        _dbContext.ResearchAreas.Remove(area);
        await _dbContext.SaveChangesAsync();

        TempData["StatusMessage"] = "Research area deleted.";
        return RedirectToAction(nameof(Dashboard));
    }

    public IActionResult CreateUser()
    {
        return View(new UserCreateViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateUser(UserCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var existing = await _userManager.FindByEmailAsync(model.Email);
        if (existing is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "Email is already in use.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);
        TempData["StatusMessage"] = $"User created with role {model.Role}.";
        return RedirectToAction(nameof(Dashboard));
    }

    public async Task<IActionResult> Reassign(int id)
    {
        var proposal = await _dbContext.ProjectProposals
            .AsNoTracking()
            .Include(x => x.MatchedSupervisor)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == ProposalStatus.Matched);

        if (proposal is null)
        {
            return NotFound();
        }

        var supervisorRoleUserIds = await _dbContext.UserRoles
            .AsNoTracking()
            .Join(_dbContext.Roles.Where(r => r.Name == "Supervisor"),
                ur => ur.RoleId,
                r => r.Id,
                (ur, _) => ur.UserId)
            .ToListAsync();

        var experts = await _dbContext.SupervisorExpertises
            .AsNoTracking()
            .Where(x => x.ResearchAreaId == proposal.ResearchAreaId)
            .Select(x => x.SupervisorId)
            .Distinct()
            .ToListAsync();

        var eligibleSupervisors = await _dbContext.Users
            .AsNoTracking()
            .Where(x => supervisorRoleUserIds.Contains(x.Id) && experts.Contains(x.Id))
            .OrderBy(x => x.FullName)
            .Select(x => new SelectListItem
            {
                Value = x.Id,
                Text = $"{x.FullName} ({x.Email})"
            })
            .ToListAsync();

        var vm = new ReassignMatchViewModel
        {
            ProposalId = proposal.Id,
            ProposalTitle = proposal.Title,
            CurrentSupervisorName = proposal.MatchedSupervisor?.FullName ?? "Not Assigned",
            NewSupervisorId = proposal.MatchedSupervisorId,
            Supervisors = eligibleSupervisors
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reassign(ReassignMatchViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.NewSupervisorId))
        {
            ModelState.AddModelError(nameof(model.NewSupervisorId), "Please select a supervisor.");
        }

        var proposal = await _dbContext.ProjectProposals
            .Include(x => x.ResearchArea)
            .FirstOrDefaultAsync(x => x.Id == model.ProposalId && x.Status == ProposalStatus.Matched);

        if (proposal is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return await Reassign(model.ProposalId);
        }

        proposal.MatchedSupervisorId = model.NewSupervisorId;
        proposal.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        TempData["StatusMessage"] = "Project reassigned successfully.";
        return RedirectToAction(nameof(Dashboard));
    }
}
