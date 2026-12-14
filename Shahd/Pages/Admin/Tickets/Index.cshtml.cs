using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Pages.Admin.Tickets;

[Authorize(Roles = "Administrator")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public IndexModel(ApplicationDbContext db) => _db = db;

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int? CategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Priority { get; set; }
    public List<Ticket> Tickets { get; set; } = [];
    public List<TicketCategory> Categories { get; set; } = [];

    public async Task OnGetAsync()
    {
        Categories = await _db.TicketCategories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        var query = _db.Tickets.AsNoTracking().Include(t => t.Category).Include(t => t.Requester).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(t => t.Subject.Contains(term) || t.TicketNumber.Contains(term) || t.Description.Contains(term));
        }
        if (!string.IsNullOrWhiteSpace(Status)) query = query.Where(t => t.Status == Status);
        if (CategoryId.HasValue) query = query.Where(t => t.CategoryId == CategoryId.Value);
        if (!string.IsNullOrWhiteSpace(Priority)) query = query.Where(t => t.Priority == Priority);
        Tickets = await query.OrderByDescending(t => t.UpdatedAt).Take(500).ToListAsync();
    }
}