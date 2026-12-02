using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Repositories;

public interface ISupportTicketRepository
{
    Task<PageResponse<SupportTicketListItemDto>> GetTicketsAsync(Guid? userId, int pageIndex, int pageSize,
        SupportTicketsSortBy sortBy, SortDirection sortDirection, IEnumerable<SupportTicketStatus>? statuses,
        CancellationToken cancellationToken = default);

    Task<SupportTicketListItemDto?> GetTicketAsync(Guid ticketId, CancellationToken cancellationToken = default);
}
