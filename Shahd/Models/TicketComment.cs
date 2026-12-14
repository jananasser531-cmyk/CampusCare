using System.ComponentModel.DataAnnotations;

namespace CampusCare.Models
{
    public class TicketComment
    {
        public int Id { get; set; }
        public int TicketId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
         public bool IsInternal { get; set; }
        public DateTime CreatedAt { get; set; }
        public Ticket Ticket { get; set; } = null!;
        public ApplicationUser User { get; set; } = null!;
    }
}
