namespace Sizzle.Application.Dtos.Monetization;

public sealed record AdEarningListItemDto(
    Guid Id,
    Guid UserId,
    string UserEmail,
    int AdViewCount,
    decimal Amount,
    string Currency,
    string StripeTransferId,
    DateTime CreatedAt);


