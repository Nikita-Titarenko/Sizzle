using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Users;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Users;

public sealed class UsersRequestModel : PaginationRequestModel
{
    public new string? Search { get; init; }

    public UsersSortBy SortBy { get; init; } = UsersSortBy.Name;

    public SortDirection SortDirection { get; init; } = SortDirection.Asc;
}


