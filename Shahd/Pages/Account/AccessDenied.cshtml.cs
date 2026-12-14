using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace CampusCare.Pages.Account;

[AllowAnonymous]
public class AccessDeniedModel : PageModel { }