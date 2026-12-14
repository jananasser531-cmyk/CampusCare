using CampusCare.Data;
using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace CampusCare.Pages.Admin.Categories;

[Authorize(Roles = "Administrator")]
public class EditModel : PageModel
{
    private readonly ApplicationDbContext _db;
    public EditModel(ApplicationDbContext db) => _db = db;
    [BindProperty] public InputModel Input { get; set; } = new();
    public class InputModel
    {
        public int Id { get; set; }
        [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
        [StringLength(500)] public string Description { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
    public async Task<IActionResult> OnGetAsync(int id)
    {
        var category = await _db.TicketCategories.FindAsync(id);
        if (category is null) return NotFound();
        Input = new InputModel { Id = category.Id, Name = category.Name, Description = category.Description, IsActive = category.IsActive };
        return Page();
    }
    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (id != Input.Id) return BadRequest();
        var category = await _db.TicketCategories.FindAsync(id);
        if (category is null) return NotFound();
        var name = Input.Name?.Trim() ?? string.Empty;
        if (await _db.TicketCategories.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower()))
            ModelState.AddModelError("Input.Name", "A category with this name already exists.");
        if (!ModelState.IsValid) return Page();
        category.Name = name;
        category.Description = Input.Description?.Trim() ?? string.Empty;
        category.IsActive = Input.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Category updated.";
        return RedirectToPage("Index");
    }
}