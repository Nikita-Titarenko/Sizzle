using System.ComponentModel.DataAnnotations.Schema;

namespace Sizzle.Domain.Entities;

public class SupportTicket
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public string Subject { get; set; } = string.Empty;

    public bool IsClosed { get; set; }

    [NotMapped]
    public SupportTicketStatus Status
    {
        get => IsClosed ? SupportTicketStatus.Closed : SupportTicketStatus.Open;
        set => IsClosed = value == SupportTicketStatus.Closed;
    }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public ICollection<SupportTicketMessage> Messages { get; set; } = [];
}
