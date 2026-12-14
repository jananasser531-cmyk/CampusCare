
using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CampusCare.Pages.Agent
{
    [Authorize(Roles = "SupportAgent")]
    public class AssignedTicketsModel : PageModel
    {
        private readonly ApplicationDbContext _context;

        public AssignedTicketsModel(ApplicationDbContext context)
        {
            _context = context;
        }

        public IList<Ticket> Tickets { get; set; } = new List<Ticket>();

        public async Task OnGetAsync()
        {
            var agentId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            Tickets = await _context.Tickets
                .Where(t => t.AssignedAgentId == agentId)
                .Include(t => t.Category)
                .AsNoTracking()
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();
        }
    }
}
