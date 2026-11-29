using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Subscriptions;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class SubscriptionOrderRepository(ApplicationDbContext dbContext, ILogger<SubscriptionOrderRepository>? logger = null)
    : BaseRepository(dbContext), ISubscriptionOrderRepository
{
    private readonly ILogger<SubscriptionOrderRepository> logger = logger ?? NullLogger<SubscriptionOrderRepository>.Instance;

    public async Task<IReadOnlyList<SubscriptionOrder>> GetPaidByUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.subscription_orders.get_paid_by_user");
        return await DbContext.SubscriptionOrders.AsNoTracking()
            .Where(order => order.UserId == userId && order.IsPaid)
            .OrderByDescending(order => order.StartsAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<PageResponse<SubscriptionOrderListItemDto>> GetSubscriptionOrdersAsync(int pageIndex, int pageSize,
        string? search, SubscriptionOrdersSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.subscription_orders.get_admin_page");
        IQueryable<SubscriptionOrder> query = DbContext.SubscriptionOrders.AsNoTracking();

        var searchValue = search?.Trim();
        if (!string.IsNullOrWhiteSpace(searchValue))
        {
            var hasOrderId = Guid.TryParse(searchValue, out var orderId);
            var hasUserId = Guid.TryParse(searchValue, out var userId);
            var hasAmount = decimal.TryParse(searchValue, out var amount);
            var hasPlan = Enum.TryParse<SubscriptionPlan>(searchValue, true, out var plan);

            query = query.Where(order =>
                (hasOrderId && order.Id == orderId)
                || (hasUserId && order.UserId == userId)
                || (hasAmount && order.Amount == amount)
                || (hasPlan && order.Plan == plan)
                || (order.User.Email != null && order.User.Email.Contains(searchValue))
                || order.Currency.Contains(searchValue));
        }

        query = sortBy switch
        {
            SubscriptionOrdersSortBy.ExpiresAt => sortDirection == SortDirection.Asc
                ? query.OrderBy(order => order.ExpiresAt).ThenBy(order => order.Id)
                : query.OrderByDescending(order => order.ExpiresAt).ThenByDescending(order => order.Id),
            SubscriptionOrdersSortBy.Amount => sortDirection == SortDirection.Asc
                ? query.OrderBy(order => order.Amount).ThenBy(order => order.Id)
                : query.OrderByDescending(order => order.Amount).ThenByDescending(order => order.Id),
            SubscriptionOrdersSortBy.UserEmail => sortDirection == SortDirection.Asc
                ? query.OrderBy(order => order.User.Email).ThenBy(order => order.Id)
                : query.OrderByDescending(order => order.User.Email).ThenByDescending(order => order.Id),
            _ => sortDirection == SortDirection.Asc
                ? query.OrderBy(order => order.CreatedAt).ThenBy(order => order.Id)
                : query.OrderByDescending(order => order.CreatedAt).ThenByDescending(order => order.Id)
        };

        return await ToPageAsync(query.Select(order => new SubscriptionOrderListItemDto(
            order.Id,
            order.UserId,
            order.User.Email ?? string.Empty,
            order.Plan,
            order.Amount,
            order.Currency,
            order.CreatedAt,
            order.StartsAt,
            order.ExpiresAt,
            order.IsPaid)), pageIndex, pageSize, cancellationToken);
    }

}