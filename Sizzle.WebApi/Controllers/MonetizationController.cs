using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Monetization;
using Sizzle.Application.Services.Monetization;
using Sizzle.Domain.Common;
using Sizzle.WebApi.Requests.Base;
using Sizzle.WebApi.Requests.Monetization;

namespace Sizzle.WebApi.Controllers;

[Route("api/[controller]")]
[Authorize]
public sealed class MonetizationController(IMonetizationService monetizationService,
    ILogger<BaseController> logger) : BaseController(logger)
{
    /// <summary>Process Stripe webhook events for connected-account onboarding and payouts.</summary>
    /// <remarks>ErrorKey.BadRequest — invalid Stripe signature or payload.</remarks>
    [HttpPost("stripe/webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> StripeWebhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var result = await monetizationService.ProcessWebhookAsync(payload, Request.Headers["Stripe-Signature"].ToString(), cancellationToken);
        return result.IsSuccess ? Ok() : HandleErrors(result);
    }

    /// <summary>Get the current user's connected account status.</summary>
    /// <remarks>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.NotFound — the current user does not exist (404).</para>
    /// </remarks>
    [HttpGet("connected-account/status")]
    [ProducesResponseType(typeof(ConnectedAccountStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ConnectedAccountStatusDto>> ConnectedAccountStatus(CancellationToken cancellationToken)
    {
        var result = await monetizationService.GetConnectedAccountStatusAsync(GetUserId(), cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    /// <summary>Get a paged list of ad earnings for the current user.</summary>
    /// <remarks>ErrorKey.Incorrect — missing or invalid JWT (401).</remarks>
    [HttpGet("earnings")]
    [ProducesResponseType(typeof(PageResponse<AdEarningDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PageResponse<AdEarningDto>>> Earnings([FromQuery] PaginationRequestModel request,
        CancellationToken cancellationToken)
    {
        var page = await monetizationService.GetEarningsAsync(GetUserId(), request.PageIndex, request.PageSize, cancellationToken);
        return Ok(page);
    }

    /// <summary>Run ad earnings processing in development mode.</summary>
    /// <remarks>Returns 404 when called outside the Development environment.</remarks>
    [HttpPost("dev/process-ad-earnings")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> ProcessAdEarnings([FromServices] IWebHostEnvironment environment, CancellationToken cancellationToken)
    {
        if (!environment.IsDevelopment())
        {
            return NotFound();
        }

        await monetizationService.ProcessAdEarningsAsync(cancellationToken);
        return Ok();
    }

    /// <summary>Get a paged list of ad earnings for admins.</summary>
    /// <remarks>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.Forbidden — admin role is required (403).</para>
    /// </remarks>
    [HttpGet("ad-earnings")]
    [ProducesResponseType(typeof(PageResponse<AdEarningListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResponse<AdEarningListItemDto>>> GetAdEarnings([FromQuery] AdEarningsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await monetizationService.GetAdEarningsAsync(GetUserRoles(), ToPagination(request), request.SortBy,
            request.SortDirection, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    private static PaginationDto ToPagination(PaginationRequestModel model) => new()
    {
        PageIndex = model.PageIndex,
        PageSize = model.PageSize,
        Search = model.Search
    };
}

