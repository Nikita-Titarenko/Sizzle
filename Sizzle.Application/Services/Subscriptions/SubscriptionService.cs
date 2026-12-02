using Microsoft.Extensions.Logging;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Subscriptions;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Services.Subscriptions;

public sealed class SubscriptionService(
    ISubscriptionOrderRepository orders,
    IRepository<SubscriptionOrder> subscriptionOrderRepository,
    IUserFollowerRepository users,
    IUnitOfWork unitOfWork,
    IStripeGateway gateway,
    ISubscriptionReadCache readCache,
    ILogger<SubscriptionService> logger) : ISubscriptionService
{
    public IReadOnlyList<SubscriptionPlanDto> GetPlans()
    {
        return Enum.GetValues<SubscriptionPlan>()
            .Select(plan => new SubscriptionPlanDto(
                (int)plan,
                plan.ToString(),
                plan switch
                {
                    SubscriptionPlan.Monthly => 1,
                    SubscriptionPlan.HalfYearly => 6,
                    SubscriptionPlan.Yearly => 12,
                    _ => throw new ArgumentOutOfRangeException(nameof(plan))
                },
                gateway.GetPrice(plan),
                "UAH"))
            .ToArray();
    }

    public async Task<Result<SubscriptionCheckoutDto>> StartCheckoutAsync(Guid userId, SubscriptionPlan plan, CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(plan))
        {
            logger.LogWarning("Checkout rejected for user {UserId}: invalid plan {Plan}", userId, plan);
            return new Result<SubscriptionCheckoutDto>
            {
                Errors = [new Error { Key = ErrorKey.BadRequest, Message = "Unknown subscription plan" }]
            };
        }

        if (!await users.UserExistsAsync(userId, cancellationToken))
        {
            logger.LogWarning("Checkout rejected: user {UserId} not found", userId);
            return new Result<SubscriptionCheckoutDto>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "User not found" }]
            };
        }

        // Plans are one-off payments: the next one can be bought once the current one runs out.
        if ((await GetStatusAsync(userId, cancellationToken)).RemainingSeconds > 0)
        {
            logger.LogWarning("Checkout rejected for user {UserId}: Premium is still active", userId);
            return new Result<SubscriptionCheckoutDto>
            {
                Errors = [new Error { Key = ErrorKey.AlreadyExists, Message = "Premium is already active" }]
            };
        }

        var order = new SubscriptionOrder
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Plan = plan,
            Amount = gateway.GetPrice(plan),
            CreatedAt = DateTime.UtcNow
        };
        subscriptionOrderRepository.Add(order);
        await unitOfWork.CommitAsync(cancellationToken);
        var checkout = await gateway.CreateCheckoutAsync(order);
        logger.LogInformation("Subscription checkout created for order {OrderId} and user {UserId}", order.Id, userId);
        return new Result<SubscriptionCheckoutDto> { Value = checkout };
    }

    public async Task<Result> ProcessWebhookAsync(string payload, string signature, CancellationToken cancellationToken = default)
    {
        if (!gateway.TryParseWebhook(payload, signature, out var payment))
        {
            logger.LogWarning("Subscription webhook rejected: invalid signature or payload");
            return InvalidWebhook();
        }

        if (payment == null)
        {
            return new Result();
        }

        var order = await subscriptionOrderRepository.GetAsync(cancellationToken, payment.OrderId);
        if (order == null || order.Currency != payment.Currency.ToUpperInvariant()
            || order.Amount * 100 != payment.AmountTotal)
        {
            logger.LogWarning("Subscription webhook rejected: order {OrderId} missing or payment mismatch", payment.OrderId);
            return InvalidWebhook();
        }

        var activated = await ActivateAsync(order, DateTime.UtcNow, cancellationToken);
        if (activated != null)
        {
            logger.LogInformation("Subscription order {OrderId} activated for user {UserId}", activated.Id, activated.UserId);
            await readCache.UpdateAsync(activated.UserId, new SubscriptionHistoryDto(
                activated.Id, activated.Plan, activated.Amount, activated.Currency,
                activated.StartsAt!.Value, activated.ExpiresAt!.Value));
        }
        return new Result();
    }

    public async Task<SubscriptionStatusDto> GetStatusAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var history = await readCache.GetHistoryAsync(userId, async () =>
            (await orders.GetPaidByUserAsync(userId, cancellationToken)).Select(order => new SubscriptionHistoryDto(
                order.Id, order.Plan, order.Amount, order.Currency,
                order.StartsAt!.Value, order.ExpiresAt!.Value)).ToArray());
        var now = DateTime.UtcNow;
        var latestEnd = history.Count == 0 ? (DateTime?)null : history.Max(order => order.ExpiresAt);
        var remainingSeconds = latestEnd > now
            ? (long)Math.Ceiling((latestEnd.Value - now).TotalSeconds)
            : 0;

        return new SubscriptionStatusDto(remainingSeconds, history);
    }

    private async Task<SubscriptionOrder?> ActivateAsync(SubscriptionOrder order, DateTime now, CancellationToken cancellationToken)
    {
        if (order.IsPaid)
        {
            return null;
        }

        var currentEnd = (await orders.GetPaidByUserAsync(order.UserId, cancellationToken))
            .Where(item => item.ExpiresAt > now)
            .Max(item => item.ExpiresAt);
        var startsAt = currentEnd ?? now;

        order.StartsAt = startsAt;
        order.ExpiresAt = order.Plan switch
        {
            SubscriptionPlan.Monthly => startsAt.AddMonths(1),
            SubscriptionPlan.HalfYearly => startsAt.AddMonths(6),
            SubscriptionPlan.Yearly => startsAt.AddYears(1),
            _ => throw new InvalidOperationException("Unknown subscription plan")
        };
        order.IsPaid = true;
        await unitOfWork.CommitAsync(cancellationToken);
        return order;
    }

    public async Task<Result<PageResponse<SubscriptionOrderListItemDto>>> GetSubscriptionOrdersAsync(IEnumerable<string> roles,
        PaginationDto pagination, SubscriptionOrdersSortBy sortBy, SortDirection sortDirection,
        CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(roles))
        {
            return Forbidden<PageResponse<SubscriptionOrderListItemDto>>();
        }

        return new Result<PageResponse<SubscriptionOrderListItemDto>>
        {
            Value = await orders.GetSubscriptionOrdersAsync(pagination.PageIndex, pagination.PageSize,
                pagination.Search, sortBy, sortDirection, cancellationToken)
        };
    }

    private static Result InvalidWebhook() => new()
    {
        Errors = [new Error { Key = ErrorKey.BadRequest, Message = "Invalid Stripe webhook" }]
    };

    private static bool IsAdmin(IEnumerable<string> roles)
    {
        return roles.Any(role => string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase));
    }

    private static Result<T> Forbidden<T>() => new()
    {
        Errors = [new Error { Key = ErrorKey.Forbidden, Message = "Admin access required" }]
    };
}
