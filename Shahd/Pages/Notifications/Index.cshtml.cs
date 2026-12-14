using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CampusCare.Pages.Notifications;

[Authorize]
public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public IndexModel(ApplicationDbContext db) => _db = db;
    public List<Notification> Items { get; set; } = [];
    public async Task<IActionResult> OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Challenge();
        Items = await _db.Notifications.Where(n => n.UserId == userId)
            .Include(n => n.Ticket).OrderByDescending(n => n.CreatedAt).Take(100).ToListAsync();
        return Page();
    }
    public async Task<IActionResult> OnPostReadAsync(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId is null) return Challenge();
        var item = await _db.Notifications.FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);
        if (item is null) return NotFound();
        item.IsRead = true;
        await _db.SaveChangesAsync();
        return RedirectToPage();
    }
}