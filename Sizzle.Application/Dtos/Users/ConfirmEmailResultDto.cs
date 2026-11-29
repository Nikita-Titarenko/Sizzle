namespace Sizzle.Application.Dtos.Users;

public class ConfirmEmailResultDto
{
    public required string JwtToken { get; init; }

    public IReadOnlyList<string> Roles { get; init; } = [];
}
