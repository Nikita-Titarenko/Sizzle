using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Application.Repositories;

namespace Sizzle.Infrastructure.Repositories;

public sealed class SupportTicketMessageRepository(ApplicationDbContext dbContext,
    ILogger<SupportTicketMessageRepository>? logger = null) : BaseRepository(dbContext), ISupportTicketMessageRepository
{
    private readonly ILogger<SupportTicketMessageRepository> logger = logger ?? NullLogger<SupportTicketMessageRepository>.Instance;

    public async Task<PageResponse<SupportTicketMessageDto>> GetTicketMessagesAsync(Guid ticketId, int pageIndex, int pageSize,
        SupportTicketMessagesSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.support_ticket_messages.get_page");
        var baseQuery = DbContext.SupportTicketMessages.AsNoTracking()
            .Where(message => message.TicketId == ticketId);

        var sortedQuery = sortBy switch
        {
            _ => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(message => message.CreatedAt).ThenBy(message => message.Id)
                : baseQuery.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
        };

        var query = sortedQuery.Select(message => new SupportTicketMessageDto(
                message.Id,
                message.TicketId,
                message.SenderId,
                message.Sender!.Email ?? string.Empty,
            message.Sender.Name,
            null,
                message.IsAdminMessage,
                message.Text,
                message.CreatedAt));

        return await ToPageAsync(query, pageIndex, pageSize, cancellationToken);
    }
}
