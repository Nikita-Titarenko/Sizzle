using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;

namespace Sizzle.Application.Repositories;

public interface ISupportTicketMessageRepository
{
    Task<PageResponse<SupportTicketMessageDto>> GetTicketMessagesAsync(Guid ticketId, int pageIndex, int pageSize,
        SupportTicketMessagesSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default);
}
