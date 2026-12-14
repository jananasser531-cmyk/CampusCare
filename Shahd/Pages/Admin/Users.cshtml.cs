using CampusCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Pages.Admin;

[Authorize(Roles = "Administrator")]
public class UsersModel : PageModel
{
    private static readonly string[] ManagedRoles = ["Requester", "SupportAgent", "Administrator"];
    private readonly UserManager<ApplicationUser> _users;
    private readonly RoleManager<IdentityRole> _roles;

    public UsersModel(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
    {
        _users = users;
        _roles = roles;
    }

    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    public List<UserRow> Results { get; set; } = [];
    public string[] AvailableRoles => ManagedRoles;

    public sealed record UserRow(string Id, string Name, string Email, string Role, bool IsActive);

    public async Task OnGetAsync()
    {
        var query = _users.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(u => u.FullName.Contains(term) || (u.Email != null && u.Email.Contains(term)));
        }
        foreach (var user in await query.OrderBy(u => u.FullName).Take(200).ToListAsync())
        {
            var userRoles = await _users.GetRolesAsync(user);
            var active = !user.LockoutEnabled || user.LockoutEnd == null || user.LockoutEnd <= DateTimeOffset.UtcNow;
            Results.Add(new UserRow(user.Id, user.FullName, user.Email ?? "", userRoles.FirstOrDefault() ?? "—", active));
        }
    }

    public async Task<IActionResult> OnPostRoleAsync(string userId, string role)
    {
        if (!ManagedRoles.Contains(role) || !await _roles.RoleExistsAsync(role))
            return BadRequest("Unknown role.");
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return NotFound();
        if (userId == _users.GetUserId(User) && role != "Administrator")
            return BadRequest("You cannot remove your own administrator role.");
        var current = await _users.GetRolesAsync(user);
        if (current.Count == 1 && current[0] == role)
        {
            TempData["Success"] = "User already has that role.";
            return RedirectToPage(new { Search });
        }
        if (current.Contains("Administrator") && role != "Administrator" && !await HasOtherActiveAdminAsync(user.Id))
        {
            TempData["Error"] = "The last active administrator cannot be demoted.";
            return RedirectToPage(new { Search });
        }
        if (!current.Contains(role))
        {
            var add = await _users.AddToRoleAsync(user, role);
            if (!add.Succeeded) return BadRequest(string.Join("; ", add.Errors.Select(e => e.Description)));
        }
        var rolesToRemove = current.Where(existing => existing != role).ToList();
        if (rolesToRemove.Count > 0)
        {
            var remove = await _users.RemoveFromRolesAsync(user, rolesToRemove);
            if (!remove.Succeeded)
            {
                if (!current.Contains(role)) await _users.RemoveFromRoleAsync(user, role);
                return BadRequest(string.Join("; ", remove.Errors.Select(e => e.Description)));
            }
        }
        TempData["Success"] = "User role updated.";
        return RedirectToPage(new { Search });
    }

    public async Task<IActionResult> OnPostActiveAsync(string userId, bool activate)
    {
        var user = await _users.FindByIdAsync(userId);
        if (user is null) return NotFound();
        if (!activate && userId == _users.GetUserId(User))
            return BadRequest("You cannot deactivate your own account.");
        var userRoles = await _users.GetRolesAsync(user);
        if (!activate && userRoles.Contains("Administrator") && !await HasOtherActiveAdminAsync(user.Id))
        {
            TempData["Error"] = "The last active administrator cannot be deactivated.";
            return RedirectToPage(new { Search });
        }

        user.LockoutEnabled = !activate;
        user.LockoutEnd = activate ? null : DateTimeOffset.MaxValue;
        var result = await _users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(string.Join("; ", result.Errors.Select(e => e.Description)));
        TempData["Success"] = activate ? "Account activated." : "Account deactivated.";
        return RedirectToPage(new { Search });
    }

    private async Task<bool> HasOtherActiveAdminAsync(string exceptUserId)
    {
        var admins = await _users.GetUsersInRoleAsync("Administrator");
        return admins.Any(u => u.Id != exceptUserId &&
            (!u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow));
    }
}