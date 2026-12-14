using CampusCare.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public IndexModel(ApplicationDbContext db) => _db = db;
    public int TotalTickets { get; private set; }
    public int OpenTickets { get; private set; }
    public int ResolvedTickets { get; private set; }
    public int ActiveAgents { get; private set; }
    public List<(string Category, int Count)> ByCategory { get; private set; } = [];
    public async Task OnGetAsync()
    {
        TotalTickets = await _db.Tickets.CountAsync();
        OpenTickets = await _db.Tickets.CountAsync(t => t.Status == "Open" || t.Status == "In Progress" || t.Status == "Waiting for Requester");
        ResolvedTickets = await _db.Tickets.CountAsync(t => t.Status == "Resolved" || t.Status == "Closed");
        ActiveAgents = await _db.Users.Join(_db.UserRoles, u => u.Id, ur => ur.UserId, (u, ur) => new { u, ur })
            .Join(_db.Roles, x => x.ur.RoleId, r => r.Id, (x, r) => new { x.u, r.Name })
            .Where(x => x.Name == "SupportAgent" && (!x.u.LockoutEnabled || x.u.LockoutEnd == null || x.u.LockoutEnd <= DateTimeOffset.UtcNow))
            .Select(x => x.u.Id).Distinct().CountAsync();
        var categoryCounts = await _db.Tickets.GroupBy(t => t.Category.Name)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .OrderByDescending(x => x.Count).ToListAsync();
        ByCategory = categoryCounts.Select(x => (x.Category, x.Count)).ToList();
    }
}