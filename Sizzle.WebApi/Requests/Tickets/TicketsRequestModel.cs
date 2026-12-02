using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Domain.Entities;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Tickets;

public sealed class TicketsRequestModel : PaginationRequestModel
{
    public IEnumerable<SupportTicketStatus>? Statuses { get; init; }

    public SupportTicketsSortBy SortBy { get; init; } = SupportTicketsSortBy.UpdatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;
}
