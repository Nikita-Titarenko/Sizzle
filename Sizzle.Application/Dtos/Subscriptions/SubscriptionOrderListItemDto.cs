using Sizzle.Domain.Entities;

namespace Sizzle.Application.Dtos.Subscriptions;

public sealed record SubscriptionOrderListItemDto(
    Guid Id,
    Guid UserId,
    string UserEmail,
    SubscriptionPlan Plan,
    decimal Amount,
    string Currency,
    DateTime CreatedAt,
    DateTime? StartsAt,
    DateTime? ExpiresAt,
    bool IsPaid);


