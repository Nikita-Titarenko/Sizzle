using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Tickets;

public sealed class TicketMessagesRequestModel : PaginationRequestModel
{
    public SupportTicketMessagesSortBy SortBy { get; init; } = SupportTicketMessagesSortBy.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}
