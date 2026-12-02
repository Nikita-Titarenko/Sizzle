namespace Sizzle.Application.Dtos.Logs;

public sealed record LogListItemDto(
    DateTime TimestampUtc,
    LogSeverity Severity,
    string Text);


