using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Monetization;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Monetization;

public sealed class AdEarningsRequestModel : PaginationRequestModel
{
    public AdEarningsSortBy SortBy { get; init; } = AdEarningsSortBy.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}


