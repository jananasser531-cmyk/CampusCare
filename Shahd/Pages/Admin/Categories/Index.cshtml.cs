using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Pages.Admin.Categories;

[Authorize(Roles = "Administrator")]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public IndexModel(ApplicationDbContext db) => _db = db;
    public List<TicketCategory> Categories { get; set; } = [];
    public async Task OnGetAsync() => Categories = await _db.TicketCategories.AsNoTracking()
        .OrderBy(c => c.Name).ToListAsync();
}