using System.ComponentModel.DataAnnotations;

namespace CampusCare.Models;

public class Notification
{
    public int Id { get; set; }
    [Required]
    public string UserId { get; set; } = string.Empty;
    [Required, StringLength(300)]
    public string Message { get; set; } = string.Empty;
    public int? TicketId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Ticket? Ticket { get; set; }
}