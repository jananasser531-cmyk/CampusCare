using CampusCare.Data;
using CampusCare.Models;
using Microsoft.EntityFrameworkCore;

namespace CampusCare.Services;

public interface ITicketWorkflowService
{
    IReadOnlyCollection<string> Statuses { get; }
    Task ChangeStatusAsync(Ticket ticket, string newStatus, string actorId, string? resolutionSummary);
    Task AssignAsync(Ticket ticket, string? agentId, string actorId);
    Task AddCommentAsync(Ticket ticket, string authorId, string content, bool isInternal);
}

public sealed class TicketWorkflowService : ITicketWorkflowService
{
    private readonly ApplicationDbContext _db;
    private static readonly IReadOnlyDictionary<string, string[]> AllowedTransitions =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            ["Open"] = ["In Progress", "Waiting for Requester", "Resolved", "Closed"],
            ["In Progress"] = ["Waiting for Requester", "Resolved", "Closed"],
            ["Waiting for Requester"] = ["In Progress", "Resolved", "Closed"],
            ["Resolved"] = ["In Progress", "Closed"],
            ["Closed"] = []
        };

    public TicketWorkflowService(ApplicationDbContext db) => _db = db;

    public IReadOnlyCollection<string> Statuses => AllowedTransitions.Keys.ToArray();

    public async Task ChangeStatusAsync(Ticket ticket, string newStatus, string actorId, string? resolutionSummary)
    {
        var target = AllowedTransitions.Keys.FirstOrDefault(s =>
            string.Equals(s, newStatus?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (target is null)
            throw new InvalidOperationException("Choose a valid ticket status.");
        if (string.Equals(ticket.Status, target, StringComparison.OrdinalIgnoreCase))
        {
            if (target == "Resolved")
            {
                if (string.IsNullOrWhiteSpace(resolutionSummary))
                    throw new InvalidOperationException("Add a resolution summary before resolving this ticket.");
                var summary = resolutionSummary.Trim();
                if (ticket.ResolutionSummary != summary)
                {
                    ticket.ResolutionSummary = summary;
                    ticket.ResolvedAt ??= DateTime.UtcNow;
                    ticket.UpdatedAt = DateTime.UtcNow;
                    await _db.SaveChangesAsync();
                }
            }
            return;
        }
        if (!AllowedTransitions.TryGetValue(ticket.Status, out var next) || !next.Contains(target))
            throw new InvalidOperationException($"A ticket cannot move from {ticket.Status} to {target}.");
        if (target == "Resolved" && string.IsNullOrWhiteSpace(resolutionSummary))
            throw new InvalidOperationException("Add a resolution summary before resolving this ticket.");

        var previous = ticket.Status;
        ticket.Status = target;
        ticket.UpdatedAt = DateTime.UtcNow;
        if (target == "Resolved")
        {
            ticket.ResolvedAt = DateTime.UtcNow;
            ticket.ResolutionSummary = resolutionSummary!.Trim();
        }
        else if (previous == "Resolved")
        {
            ticket.ResolvedAt = null;
            ticket.ResolutionSummary = null;
        }

    _db.TicketStatusHistories.Add(new TicketStatusHistory
        {
            TicketId = ticket.Id,
            OldStatus = previous,
            NewStatus = target,
            ChangedById = actorId,
            ChangedAt = DateTime.UtcNow
        });
        _db.Notifications.Add(new Notification
        {
            UserId = ticket.RequesterId,
            TicketId = ticket.Id,
            Message = $"Ticket {ticket.TicketNumber} status changed to {target}.",
            CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
    }

    public async Task AssignAsync(Ticket ticket, string? agentId, string actorId)
    {
        if (!string.IsNullOrWhiteSpace(agentId))
        {
            var isAgent = await _db.UserRoles
                .Where(ur => ur.UserId == agentId)
                .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (_, r) => r.Name)
                .AnyAsync(role => role == "SupportAgent");
            var active = await _db.Users.AnyAsync(u => u.Id == agentId &&
                (!u.LockoutEnabled || u.LockoutEnd == null || u.LockoutEnd <= DateTimeOffset.UtcNow));
            if (!isAgent || !active)
                throw new InvalidOperationException("Select an active support agent.");
        }

        var previousAgentId = ticket.AssignedAgentId;
        if (previousAgentId == agentId)
            return;
        ticket.AssignedAgentId = string.IsNullOrWhiteSpace(agentId) ? null : agentId;
        ticket.UpdatedAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(previousAgentId))
        {
            _db.Notifications.Add(new Notification
            {
                UserId = previousAgentId,
                TicketId = ticket.Id,
                Message = $"Ticket {ticket.TicketNumber} is no longer assigned to you.",
                CreatedAt = DateTime.UtcNow
            });
        }
        if (ticket.AssignedAgentId is not null)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = ticket.AssignedAgentId,
                TicketId = ticket.Id,
                Message = $"Ticket {ticket.TicketNumber} was assigned to you by an administrator.",
                CreatedAt = DateTime.UtcNow
            });
        }
        if (!string.IsNullOrWhiteSpace(actorId))
        {
            _db.Notifications.Add(new Notification
            {
                UserId = actorId,
                TicketId = ticket.Id,
                Message = $"You updated the assignment for ticket {ticket.TicketNumber}.",
                CreatedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync();
    }

    public async Task AddCommentAsync(Ticket ticket, string authorId, string content, bool isInternal)
    {
        var text = content?.Trim();
        if (string.IsNullOrWhiteSpace(text) || text.Length > 4000)
            throw new InvalidOperationException("A comment must contain 1 to 4,000 characters.");

        _db.TicketComments.Add(new TicketComment
        {
            TicketId = ticket.Id,
            UserId = authorId,
            Content = text,
            IsInternal = isInternal,
            CreatedAt = DateTime.UtcNow
        });
        ticket.UpdatedAt = DateTime.UtcNow;

        if (!isInternal)
        {
            var recipientId = authorId == ticket.RequesterId ? ticket.AssignedAgentId : ticket.RequesterId;
            if (!string.IsNullOrWhiteSpace(recipientId))
            {
                _db.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    TicketId = ticket.Id,
                    Message = $"A new comment was added to ticket {ticket.TicketNumber}.",
                    CreatedAt = DateTime.UtcNow
                });
            }
        }
        await _db.SaveChangesAsync();
    }
}               