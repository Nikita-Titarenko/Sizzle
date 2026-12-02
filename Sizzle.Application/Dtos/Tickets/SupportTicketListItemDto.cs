using Sizzle.Domain.Entities;

namespace Sizzle.Application.Dtos.Tickets;

public sealed record SupportTicketListItemDto(
    Guid Id,
    Guid UserId,
    string UserEmail,
    string UserName,
    string? ImageUrl,
    string Subject,
    SupportTicketStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string LastMessageText,
    DateTime? LastMessageAt,
    bool LastMessageIsAdmin);

