namespace Sizzle.Application.Dtos.Ai;

public sealed record AiPartDto(string? Text = null, string? FileUri = null, string? MimeType = null, byte[]? Data = null);
