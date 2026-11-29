using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Subscriptions;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Repositories;

public interface ISubscriptionOrderRepository
{
    Task<IReadOnlyList<SubscriptionOrder>> GetPaidByUserAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<PageResponse<SubscriptionOrderListItemDto>> GetSubscriptionOrdersAsync(int pageIndex, int pageSize,
        string? search, SubscriptionOrdersSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default);
}