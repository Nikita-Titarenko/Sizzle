using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Logs;
using Sizzle.Application.Services.Admin;
using Sizzle.Domain.Common;
using Sizzle.WebApi.Requests.Base;
using Sizzle.WebApi.Requests.Logs;

namespace Sizzle.WebApi.Controllers;

[Route("api/logs")]
[Authorize]
public sealed class LogsController(IAdminLogReader adminLogReader, ILogger<BaseController> logger) : BaseController(logger)
{
    /// <summary>Get a paged list of application logs for admins.</summary>
    /// <remarks>
    /// <para>Supports filtering by severity and UTC date range.</para>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.Forbidden — admin role is required (403).</para>
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(PageResponse<LogListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResponse<LogListItemDto>>> GetLogs([FromQuery] LogsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await adminLogReader.GetLogsAsync(GetUserRoles(), ToPagination(request), request.SortBy, request.SortDirection,
            request.Severity, request.FromUtc, request.ToUtc, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    private static PaginationDto ToPagination(PaginationRequestModel model) => new()
    {
        PageIndex = model.PageIndex,
        PageSize = model.PageSize,
        Search = model.Search
    };
}
