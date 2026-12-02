namespace Sizzle.Application.Dtos.Tickets;

public sealed record SupportTicketMessageDto(
    Guid Id,
    Guid TicketId,
    Guid SenderId,
    string SenderEmail,
    string SenderName,
    string? SenderImageUrl,
    bool IsAdminMessage,
    string Text,
    DateTime CreatedAt);

