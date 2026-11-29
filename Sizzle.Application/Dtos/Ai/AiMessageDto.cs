namespace Sizzle.Application.Dtos.Ai;

public sealed record AiMessageDto(string Role, IReadOnlyList<AiPartDto> Parts);
