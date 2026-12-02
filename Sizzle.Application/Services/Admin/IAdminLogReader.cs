using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Logs;
using Sizzle.Domain.Common;

namespace Sizzle.Application.Services.Admin;

public interface IAdminLogReader
{
    Task<Result<PageResponse<LogListItemDto>>> GetLogsAsync(IEnumerable<string> roles, PaginationDto pagination,
        LogsSortBy sortBy, SortDirection sortDirection, LogSeverity? severity,
        DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default);
}

