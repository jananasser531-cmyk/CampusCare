using CampusCare.Data;
using CampusCare.Models;
using CampusCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CampusCare.Pages.Admin.Tickets;

[Authorize(Roles = "Administrator")]
public class DetailsModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    private readonly ITicketWorkflowService _workflow;
    public DetailsModel(ApplicationDbContext db, UserManager<ApplicationUser> users, ITicketWorkflowService workflow)
    { _db = db; _users = users; _workflow = workflow; }

    public Ticket? Ticket { get; set; }
    public IList<TicketComment> Comments { get; set; } = [];
    public IList<ApplicationUser> Agents { get; set; } = [];
    [BindProperty] public AssignmentInput Input { get; set; } = new();
    public class AssignmentInput { public string? AgentId { get; set; } }

    public async Task<IActionResult> OnGetAsync(int id) => await LoadAsync(id) ? Page() : NotFound();

    public async Task<IActionResult> OnPostAssignAsync(int id)
    {
        if (!await LoadAsync(id)) return NotFound();
        var actorId = _users.GetUserId(User);
        if (actorId is null) return Challenge();
        try
        {
            await _workflow.AssignAsync(Ticket!, Input.AgentId, actorId);
            TempData["Success"] = "Ticket assignment updated.";
            return RedirectToPage(new { id });
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError("Input.AgentId", ex.Message);
            await LoadAsync(id);
            return Page();
        }
    }

    private async Task<bool> LoadAsync(int id)
    {
        Ticket = await _db.Tickets.Include(t => t.Category).Include(t => t.Requester)
            .Include(t => t.AssignedAgent).FirstOrDefaultAsync(t => t.Id == id);
        if (Ticket is null) return false;
        Comments = await _db.TicketComments.Where(c => c.TicketId == id).Include(c => c.User)
            .OrderBy(c => c.CreatedAt).ToListAsync();
        var agents = await _users.GetUsersInRoleAsync("SupportAgent");
        Agents = agents.Where(a => !a.LockoutEnabled || a.LockoutEnd == null || a.LockoutEnd <= DateTimeOffset.UtcNow)
            .OrderBy(a => a.FullName).ToList();
        Input.AgentId = Ticket.AssignedAgentId;
        return true;
    }
}