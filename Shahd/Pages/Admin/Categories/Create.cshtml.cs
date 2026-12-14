using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CampusCare.Pages.Admin.Categories;

[Authorize(Roles = "Administrator")]
public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public CreateModel(ApplicationDbContext db) => _db = db;
    [BindProperty] public InputModel Input { get; set; } = new();
    public class InputModel
    {
        [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
        [StringLength(500)] public string Description { get; set; } = string.Empty;
    }
    public void OnGet() { }
    public async Task<IActionResult> OnPostAsync()
    {
        var name = Input.Name?.Trim() ?? string.Empty;
        if (await _db.TicketCategories.AnyAsync(c => c.Name.ToLower() == name.ToLower()))
            ModelState.AddModelError("Input.Name", "A category with this name already exists.");
        if (!ModelState.IsValid) return Page();
        _db.TicketCategories.Add(new TicketCategory { Name = name, Description = Input.Description?.Trim() ?? string.Empty, IsActive = true });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category created.";
        return RedirectToPage("Index");
    }
}