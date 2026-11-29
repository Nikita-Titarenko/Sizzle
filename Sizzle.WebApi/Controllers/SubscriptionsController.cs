using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Subscriptions;
using Sizzle.Application.Services.Subscriptions;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;
using Sizzle.WebApi.Requests.Base;
using Sizzle.WebApi.Requests.Subscriptions;

namespace Sizzle.WebApi.Controllers;

[Route("api/[controller]")]
public sealed class SubscriptionsController(ISubscriptionService subscriptions,
    ILogger<BaseController> logger) : BaseController(logger)
{
    /// <summary>Get the available subscription plans and their prices.</summary>
    [HttpGet("plans")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(IReadOnlyList<SubscriptionPlanDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<SubscriptionPlanDto>> GetPlans(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Ok(subscriptions.GetPlans());
    }

    /// <summary>Start checkout for a subscription plan.</summary>
    /// <remarks>
    /// <para>ErrorKey.BadRequest — the plan does not exist.</para>
    /// <para>ErrorKey.NotFound — the current user does not exist.</para>
    /// <para>ErrorKey.AlreadyExists — the user's Premium is still active (409).</para>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// </remarks>
    [HttpPost("{planId:int}/checkout")]
    [Authorize]
    [ProducesResponseType(typeof(SubscriptionCheckoutDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SubscriptionCheckoutDto>> Checkout(int planId, CancellationToken cancellationToken)
    {
        var result = await subscriptions.StartCheckoutAsync(GetUserId(), (SubscriptionPlan)planId, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    /// <summary>Process a Stripe payment webhook and activate a paid subscription.</summary>
    /// <remarks>ErrorKey.BadRequest — invalid Stripe signature, payload, order, or payment details.</remarks>
    [HttpPost("stripe/webhook")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult> StripeWebhook(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync(cancellationToken);
        var result = await subscriptions.ProcessWebhookAsync(payload, Request.Headers["Stripe-Signature"].ToString(), cancellationToken);
        return result.IsSuccess ? Ok() : HandleErrors(result);
    }

    /// <summary>Get the current user's subscription status and payment history.</summary>
    /// <remarks>ErrorKey.Incorrect — missing or invalid JWT (401).</remarks>
    [HttpGet]
    [Authorize]
    [ProducesResponseType(typeof(SubscriptionStatusDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SubscriptionStatusDto>> GetSubscription(CancellationToken cancellationToken)
    {
        return Ok(await subscriptions.GetStatusAsync(GetUserId(), cancellationToken));
    }

    /// <summary>Get a paged list of subscription orders for admins.</summary>
    /// <remarks>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.Forbidden — admin role is required (403).</para>
    /// </remarks>
    [HttpGet("orders")]
    [Authorize]
    [ProducesResponseType(typeof(PageResponse<SubscriptionOrderListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PageResponse<SubscriptionOrderListItemDto>>> GetOrders(
        [FromQuery] SubscriptionOrdersRequestModel request, CancellationToken cancellationToken)
    {
        var result = await subscriptions.GetSubscriptionOrdersAsync(GetUserRoles(), ToPagination(request), request.SortBy,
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
