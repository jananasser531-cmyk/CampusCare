# CampusCare - Student Frontend (Youssef)

Copy these folders into the ASP.NET Core Razor Pages project (merge `Pages/` and `wwwroot/`).

| File | Task |
|---|---|
| Pages/Shared/_Layout.cshtml | Shared navbar + footer (Bootstrap 5, responsive) |
| Pages/Shared/_StatusBadge.cshtml | Status colors (Open/In Progress/Resolved/Closed) |
| wwwroot/css/site.css | Shared theme and component styles |
| wwwroot/js/site.js | Validation, image preview, search/filter |
| Pages/Index.cshtml | Task 1 - Homepage |
| Pages/Account/Login.cshtml, Register.cshtml | Task 2 - Auth forms |
| Pages/Student/Dashboard.cshtml | Task 3 - Dashboard |
| Pages/Student/CreateTicket.cshtml | Task 4 - Create Ticket |
| Pages/Student/MyRequests.cshtml | Task 5 - My Requests |
| Pages/Student/TicketDetails.cshtml | Task 6 - Ticket Details |

## Notes for Tolba (backend)
- Every page has a `TODO (Tolba)` block with sample data: replace it with real data from the PageModel.
- Forms use field names like `Input.Email`, `Input.Subject`: bind them to a `[BindProperty] InputModel Input`.
- Show messages with `TempData["Error"]` / `TempData["Success"]`.
- Ticket Details handlers expected: `OnPostCommentAsync`, `OnPostConfirmAsync`, `OnPostReopenAsync`.
- `Pages/Account/Logout` must exist (the navbar posts to it).
- Only PUBLIC comments must reach TicketDetails. Filter internal notes out in the backend.
