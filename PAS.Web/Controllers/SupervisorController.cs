using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PAS.Web.Data;
using PAS.Web.Models;
using PAS.Web.Models.Enums;
using PAS.Web.Services.Contracts;
using PAS.Web.ViewModels;

namespace PAS.Web.Controllers;

[Authorize(Roles = "Supervisor")]
public class SupervisorController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IMatchingService _matchingService;

    public SupervisorController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IMatchingService matchingService)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _matchingService = matchingService;
    }

    public async Task<IActionResult> Dashboard()
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var expertiseAreaIds = await _dbContext.SupervisorExpertises
            .AsNoTracking()
            .Where(x => x.SupervisorId == supervisorId)
            .Select(x => x.ResearchAreaId)
            .ToListAsync();

        var proposalIdsWithInterest = await _dbContext.SupervisorInterests
            .AsNoTracking()
            .Where(x => x.SupervisorId == supervisorId)
            .Select(x => x.ProjectProposalId)
            .ToListAsync();

        var proposals = await _dbContext.ProjectProposals
            .AsNoTracking()
            .Where(x => x.Status == ProposalStatus.Pending && expertiseAreaIds.Contains(x.ResearchAreaId))
            .Include(x => x.ResearchArea)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ProposalListItemViewModel
            {
                Id = x.Id,
                Title = x.Title,
                Abstract = x.Abstract,
                TechnicalStack = x.TechnicalStack,
                ResearchArea = x.ResearchArea.Name,
                Status = x.Status.ToString(),
                CanExpressInterest = !proposalIdsWithInterest.Contains(x.Id),
                CanConfirmMatch = true
            })
            .ToListAsync();

        return View(proposals);
    }

    public async Task<IActionResult> MatchedProjects()
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var matches = await _dbContext.ProjectProposals
            .AsNoTracking()
            .Where(x => x.Status == ProposalStatus.Matched && x.MatchedSupervisorId == supervisorId)
            .Include(x => x.ResearchArea)
            .Include(x => x.SubmittedBy)
            .Select(x => new ProposalListItemViewModel
            {
                Id = x.Id,
                Title = x.Title,
                Abstract = x.Abstract,
                TechnicalStack = x.TechnicalStack,
                ResearchArea = x.ResearchArea.Name,
                Status = x.Status.ToString(),
                StudentName = x.SubmittedBy.FullName,
                StudentEmail = x.SubmittedBy.Email
            })
            .ToListAsync();

        return View(matches);
    }

    public async Task<IActionResult> ManageExpertise()
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var selectedIds = (await _dbContext.SupervisorExpertises
            .AsNoTracking()
            .Where(x => x.SupervisorId == supervisorId)
            .Select(x => x.ResearchAreaId)
            .ToListAsync())
            .ToHashSet();

        var areas = await _dbContext.ResearchAreas
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new ResearchAreaCheckboxViewModel
            {
                Id = x.Id,
                Name = x.Name,
                Selected = selectedIds.Contains(x.Id)
            })
            .ToListAsync();

        return View(new ExpertiseEditViewModel { Areas = areas });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManageExpertise(ExpertiseEditViewModel model)
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var existing = await _dbContext.SupervisorExpertises
            .Where(x => x.SupervisorId == supervisorId)
            .ToListAsync();

        _dbContext.SupervisorExpertises.RemoveRange(existing);

        var selectedIds = model.Areas.Where(x => x.Selected).Select(x => x.Id).ToList();
        foreach (var areaId in selectedIds)
        {
            _dbContext.SupervisorExpertises.Add(new SupervisorExpertise
            {
                SupervisorId = supervisorId,
                ResearchAreaId = areaId
            });
        }

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Expertise tags updated.";
        return RedirectToAction(nameof(ManageExpertise));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ExpressInterest(int id)
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var result = await _matchingService.ExpressInterestAsync(id, supervisorId);
        TempData["StatusMessage"] = result.Message;
        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmMatch(int id)
    {
        var supervisorId = _userManager.GetUserId(User);
        if (supervisorId is null)
        {
            return Challenge();
        }

        var result = await _matchingService.ConfirmMatchAsync(id, supervisorId);
        TempData["StatusMessage"] = result.Message;
        return RedirectToAction(nameof(Dashboard));
    }
}
