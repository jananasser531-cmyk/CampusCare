
using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using CampusCare.Services;
using System.ComponentModel.DataAnnotations;

namespace CampusCare.Pages.Agent
{
    [Authorize(Roles = "SupportAgent")]
    public class TicketDetailsModel : PageModel
    {
        private readonly ApplicationDbContext _context;
        private readonly ITicketWorkflowService _workflow;

        public TicketDetailsModel(ApplicationDbContext context, ITicketWorkflowService workflow)
        {
            _context = context;
            _workflow = workflow;
        }

        public Ticket? Ticket { get; set; }
         public IList<TicketComment> Comments { get; set; } = new List<TicketComment>();
        public IReadOnlyCollection<string> Statuses => _workflow.Statuses;
        [BindProperty]
        public UpdateInput Input { get; set; } = new();

         public class UpdateInput
        {
            [Required]
            public string Status { get; set; } = string.Empty;
            [StringLength(2000)]
            public string? ResolutionSummary { get; set; }
            [StringLength(4000)]
            public string? Comment { get; set; }
            public bool IsInternal { get; set; }
        }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
             if (agentId is null) return Challenge();

            Ticket = await FindAssignedTicketAsync(id, agentId);

            if (Ticket == null)
            {
                return NotFound();
            }

            await LoadCommentsAsync(id);
            Input.Status = Ticket.Status; 
            return Page();
        }

       public async Task<IActionResult> OnPostStatusAsync(int id)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (agentId is null) return Challenge();
            Ticket = await FindAssignedTicketAsync(id, agentId);
            if (Ticket is null) return NotFound();
            ModelState.Remove("Input.Comment");
            if (!ModelState.IsValid)
            {
                await LoadCommentsAsync(id);
                Input.Status = Ticket.Status;
                return Page();
            }
            try
            {
                await _workflow.ChangeStatusAsync(Ticket, Input.Status, agentId, Input.ResolutionSummary);
                TempData["Success"] = "Ticket status updated.";
                return RedirectToPage(new { id });
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("Input.Status", ex.Message);
                await ReloadForPageAsync(id, agentId);
                return Page();
            }
        }

        public async Task<IActionResult> OnPostCommentAsync(int id)
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (agentId is null) return Challenge();
            Ticket = await FindAssignedTicketAsync(id, agentId);
            if (Ticket is null) return NotFound();
            ModelState.Remove("Input.Status");
            ModelState.Remove("Input.ResolutionSummary");
            if (string.IsNullOrWhiteSpace(Input.Comment) || Input.Comment.Trim().Length > 4000)
                ModelState.AddModelError("Input.Comment", "Enter a comment of up to 4,000 characters.");
            if (!ModelState.IsValid)
            {
                await LoadCommentsAsync(id);
                Input.Status = Ticket.Status;
                return Page();
            }
            await _workflow.AddCommentAsync(Ticket, agentId, Input.Comment!, Input.IsInternal);
            TempData["Success"] = Input.IsInternal ? "Internal note added." : "Public comment added.";
            return RedirectToPage(new { id });
        }

        private Task<Ticket?> FindAssignedTicketAsync(int id, string agentId) => _context.Tickets
            .Include(t => t.Category)
            .Include(t => t.Requester)
            .FirstOrDefaultAsync(t => t.Id == id && t.AssignedAgentId == agentId);

        private Task LoadCommentsAsync(int id) => LoadCommentsCoreAsync(id);

        private async Task LoadCommentsCoreAsync(int id)
        {
            Comments = await _context.TicketComments
                .Where(c => c.TicketId == id)
                .Include(c => c.User)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();
        }

        private async Task ReloadForPageAsync(int id, string agentId)
        {
            Ticket = await FindAssignedTicketAsync(id, agentId);
            await LoadCommentsAsync(id);
            Input.Status = Ticket?.Status ?? string.Empty;  
    }
 }
}