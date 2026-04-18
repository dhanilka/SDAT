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

[Authorize(Roles = "Student")]
public class ProposalsController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;

    public ProposalsController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        _dbContext = dbContext;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var proposals = await _dbContext.ProjectProposals
            .AsNoTracking()
            .Where(x => x.SubmittedById == userId)
            .Include(x => x.ResearchArea)
            .Include(x => x.MatchedSupervisor)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ProposalListItemViewModel
            {
                Id = x.Id,
                Title = x.Title,
                Abstract = x.Abstract,
                TechnicalStack = x.TechnicalStack,
                ResearchArea = x.ResearchArea.Name,
                Status = x.Status.ToString(),
                SupervisorName = x.Status == ProposalStatus.Matched && x.MatchedSupervisor != null
                    ? x.MatchedSupervisor.FullName
                    : null,
                SupervisorEmail = x.Status == ProposalStatus.Matched && x.MatchedSupervisor != null
                    ? x.MatchedSupervisor.Email
                    : null,
                CanEdit = x.Status == ProposalStatus.Pending,
                CanWithdraw = x.Status == ProposalStatus.Pending
            })
            .ToListAsync();

        return View(proposals);
    }

    public async Task<IActionResult> Create()
    {
        var vm = new ProposalCreateEditViewModel
        {
            ResearchAreas = await GetResearchAreaOptionsAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProposalCreateEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.ResearchAreas = await GetResearchAreaOptionsAsync();
            return View(model);
        }

        var userId = _userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var proposal = new ProjectProposal
        {
            Title = model.Title.Trim(),
            Abstract = model.Abstract.Trim(),
            TechnicalStack = model.TechnicalStack.Trim(),
            ResearchAreaId = model.ResearchAreaId,
            SubmittedById = userId,
            Status = ProposalStatus.Pending,
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        };

        _dbContext.ProjectProposals.Add(proposal);
        await _dbContext.SaveChangesAsync();

        TempData["StatusMessage"] = "Project proposal submitted.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var proposal = await _dbContext.ProjectProposals.FirstOrDefaultAsync(x => x.Id == id && x.SubmittedById == userId);
        if (proposal is null)
        {
            return NotFound();
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            return Forbid();
        }

        var vm = new ProposalCreateEditViewModel
        {
            Id = proposal.Id,
            Title = proposal.Title,
            Abstract = proposal.Abstract,
            TechnicalStack = proposal.TechnicalStack,
            ResearchAreaId = proposal.ResearchAreaId,
            ResearchAreas = await GetResearchAreaOptionsAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProposalCreateEditViewModel model)
    {
        if (id != model.Id)
        {
            return BadRequest();
        }

        var userId = _userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var proposal = await _dbContext.ProjectProposals.FirstOrDefaultAsync(x => x.Id == id && x.SubmittedById == userId);
        if (proposal is null)
        {
            return NotFound();
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.ResearchAreas = await GetResearchAreaOptionsAsync();
            return View(model);
        }

        proposal.Title = model.Title.Trim();
        proposal.Abstract = model.Abstract.Trim();
        proposal.TechnicalStack = model.TechnicalStack.Trim();
        proposal.ResearchAreaId = model.ResearchAreaId;
        proposal.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Proposal updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Withdraw(int id)
    {
        var userId = _userManager.GetUserId(User);
        if (userId is null)
        {
            return Challenge();
        }

        var proposal = await _dbContext.ProjectProposals.FirstOrDefaultAsync(x => x.Id == id && x.SubmittedById == userId);
        if (proposal is null)
        {
            return NotFound();
        }

        if (proposal.Status != ProposalStatus.Pending)
        {
            return Forbid();
        }

        proposal.Status = ProposalStatus.Withdrawn;
        proposal.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        TempData["StatusMessage"] = "Proposal withdrawn.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IEnumerable<SelectListItem>> GetResearchAreaOptionsAsync()
    {
        return await _dbContext.ResearchAreas
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name, x.Id.ToString()))
            .ToListAsync();
    }
}
