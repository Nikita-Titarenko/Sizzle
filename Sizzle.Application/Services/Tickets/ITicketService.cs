using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Services.Tickets;

public interface ITicketService
{
    Task<Result<SupportTicketListItemDto>> CreateAsync(Guid userId, string subject, string text,
        CancellationToken cancellationToken = default);

    Task<Result<PageResponse<SupportTicketListItemDto>>> GetTicketsAsync(Guid userId, IEnumerable<string> roles, PaginationDto pagination,
        SupportTicketsSortBy sortBy, SortDirection sortDirection, IEnumerable<SupportTicketStatus>? statuses,
        CancellationToken cancellationToken = default);

    Task<Result<SupportTicketListItemDto>> GetTicketAsync(Guid userId, IEnumerable<string> roles, Guid ticketId,
        CancellationToken cancellationToken = default);

    Task<Result<PageResponse<SupportTicketMessageDto>>> GetMessagesAsync(Guid userId, IEnumerable<string> roles, Guid ticketId, PaginationDto pagination,
        SupportTicketMessagesSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default);

    Task<Result<SupportTicketMessageDto>> SendMessageAsync(Guid userId, IEnumerable<string> roles, Guid ticketId, string text,
        CancellationToken cancellationToken = default);

    Task<Result> CloseAsync(Guid userId, IEnumerable<string> roles, Guid ticketId, CancellationToken cancellationToken = default);
}