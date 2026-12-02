namespace Sizzle.Domain.Entities;

public class SupportTicketMessage
{
    public Guid Id { get; set; }

    public Guid TicketId { get; set; }

    public SupportTicket? Ticket { get; set; }

    public Guid SenderId { get; set; }

    public ApplicationUser? Sender { get; set; }

    public bool IsAdminMessage { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
