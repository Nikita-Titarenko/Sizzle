using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Logs;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Logs;

public sealed class LogsRequestModel : PaginationRequestModel
{
    public LogsSortBy SortBy { get; init; } = LogsSortBy.TimestampUtc;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public LogSeverity? Severity { get; init; }

    public DateTime? FromUtc { get; init; }

    public DateTime? ToUtc { get; init; }
}



