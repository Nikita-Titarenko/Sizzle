namespace Sizzle.Application.Dtos.Users;

public sealed record UserListItemDto(
    Guid Id,
    string Email,
    string Name,
    string? ImageUrl,
    bool IsBannedForever,
    DateTime? BannedUntilUtc);


