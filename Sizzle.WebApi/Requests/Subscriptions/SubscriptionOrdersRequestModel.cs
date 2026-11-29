using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Subscriptions;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Subscriptions;

public sealed class SubscriptionOrdersRequestModel : PaginationRequestModel
{
    public SubscriptionOrdersSortBy SortBy { get; init; } = SubscriptionOrdersSortBy.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}


