using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Logs;
using Sizzle.Application.Services.Admin;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Services;

public sealed class AdminLogReader(IHostEnvironment hostEnvironment) : IAdminLogReader
{
    private const string LogsDirectoryName = "logs";
    private const string GeneralDirectoryName = "general";
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss.fff";
    private const int TimestampLength = 23;
    private static readonly Regex SeverityRegex = new(@"\[(?<level>[A-Z]{3})\]", RegexOptions.Compiled);

    public async Task<Result<PageResponse<LogListItemDto>>> GetLogsAsync(IEnumerable<string> roles, PaginationDto pagination,
        LogsSortBy sortBy, SortDirection sortDirection, LogSeverity? severity,
        DateTime? fromUtc, DateTime? toUtc, CancellationToken cancellationToken = default)
    {
        if (!roles.Any(role => string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            return new Result<PageResponse<LogListItemDto>>
            {
                Errors = [new Error { Key = ErrorKey.Forbidden, Message = "Admin access required" }]
            };
        }

        var root = Path.Combine(hostEnvironment.ContentRootPath, LogsDirectoryName, GeneralDirectoryName);
        if (!Directory.Exists(root))
        {
            return new Result<PageResponse<LogListItemDto>>
            {
                Value = new PageResponse<LogListItemDto>
                {
                    Data = [],
                    TotalSize = 0,
                    PageIndex = pagination.PageIndex,
                    PageSize = pagination.PageSize
                }
            };
        }

        var files = Directory.GetFiles(root, "*.log", SearchOption.TopDirectoryOnly);
        var logs = new List<LogListItemDto>(capacity: files.Length * 10);
        var search = pagination.Search?.Trim();

        foreach (var file in files)
        {
            await using var stream = File.OpenRead(file);
            using var reader = new StreamReader(stream);
            while (!reader.EndOfStream)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line) || line.Length < TimestampLength)
                {
                    continue;
                }

                if (!DateTime.TryParseExact(line[..TimestampLength], DateFormat, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var timestampUtc))
                {
                    continue;
                }

                if (fromUtc.HasValue && timestampUtc < fromUtc.Value)
                {
                    continue;
                }

                if (toUtc.HasValue && timestampUtc > toUtc.Value)
                {
                    continue;
                }

                var parsedSeverity = ParseSeverity(line);
                if (parsedSeverity == null)
                {
                    continue;
                }

                if (severity.HasValue && parsedSeverity.Value != severity.Value)
                {
                    continue;
                }

                if (!string.IsNullOrWhiteSpace(search) && !line.Contains(search, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                logs.Add(new LogListItemDto(timestampUtc, parsedSeverity.Value, line));
            }
        }

        IEnumerable<LogListItemDto> ordered = sortBy switch
        {
            LogsSortBy.Severity => sortDirection == SortDirection.Asc
                ? logs.OrderBy(log => log.Severity).ThenBy(log => log.TimestampUtc)
                : logs.OrderByDescending(log => log.Severity).ThenByDescending(log => log.TimestampUtc),
            _ => sortDirection == SortDirection.Asc
                ? logs.OrderBy(log => log.TimestampUtc)
                : logs.OrderByDescending(log => log.TimestampUtc)
        };

        var totalSize = logs.Count;
        var offset = (long)pagination.PageIndex * pagination.PageSize;
        if (offset > int.MaxValue)
        {
            return new Result<PageResponse<LogListItemDto>>
            {
                Value = new PageResponse<LogListItemDto>
                {
                    Data = [],
                    TotalSize = totalSize,
                    PageIndex = pagination.PageIndex,
                    PageSize = pagination.PageSize
                }
            };
        }

        return new Result<PageResponse<LogListItemDto>>
        {
            Value = new PageResponse<LogListItemDto>
            {
                Data = ordered.Skip((int)offset).Take(pagination.PageSize).ToArray(),
                TotalSize = totalSize,
                PageIndex = pagination.PageIndex,
                PageSize = pagination.PageSize
            }
        };
    }

    private static LogSeverity? ParseSeverity(string line)
    {
        var match = SeverityRegex.Match(line);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups["level"].Value switch
        {
            "VRB" => LogSeverity.Verbose,
            "DBG" => LogSeverity.Debug,
            "INF" => LogSeverity.Information,
            "WRN" => LogSeverity.Warning,
            "ERR" => LogSeverity.Error,
            "FTL" => LogSeverity.Fatal,
            _ => null
        };
    }
}

