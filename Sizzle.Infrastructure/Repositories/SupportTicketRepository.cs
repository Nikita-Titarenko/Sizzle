using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class SupportTicketRepository(ApplicationDbContext dbContext, ILogger<SupportTicketRepository>? logger = null)
    : BaseRepository(dbContext), ISupportTicketRepository
{
    private const int AllStatusesCount = 2;
    private readonly ILogger<SupportTicketRepository> logger = logger ?? NullLogger<SupportTicketRepository>.Instance;

    public async Task<PageResponse<SupportTicketListItemDto>> GetTicketsAsync(Guid? userId, int pageIndex, int pageSize,
        SupportTicketsSortBy sortBy, SortDirection sortDirection, IEnumerable<SupportTicketStatus>? statuses,
        CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.support_tickets.get_page");
        var baseQuery = DbContext.SupportTickets.AsNoTracking();
        if (userId.HasValue)
        {
            baseQuery = baseQuery.Where(ticket => ticket.UserId == userId.Value);
        }

        if (statuses != null)
        {
            var selectedStatuses = statuses
                .Where(Enum.IsDefined)
                .Distinct()
                .DefaultIfEmpty(SupportTicketStatus.Open)
                .ToList();

            if (selectedStatuses.Count < AllStatusesCount)
            {
                if (selectedStatuses.Contains(SupportTicketStatus.Open))
                {
                    baseQuery = baseQuery.Where(ticket => !ticket.IsClosed);
                }
                else if (selectedStatuses.Contains(SupportTicketStatus.Closed))
                {
                    baseQuery = baseQuery.Where(ticket => ticket.IsClosed);
                }
            }
        }

        var sortedQuery = sortBy switch
        {
            SupportTicketsSortBy.UpdatedAt => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(ticket => ticket.UpdatedAt).ThenBy(ticket => ticket.Id)
                : baseQuery.OrderByDescending(ticket => ticket.UpdatedAt).ThenByDescending(ticket => ticket.Id),
            SupportTicketsSortBy.Subject => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(ticket => ticket.Subject).ThenBy(ticket => ticket.Id)
                : baseQuery.OrderByDescending(ticket => ticket.Subject).ThenByDescending(ticket => ticket.Id),
            SupportTicketsSortBy.UserEmail => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(ticket => ticket.User!.Email).ThenBy(ticket => ticket.Id)
                : baseQuery.OrderByDescending(ticket => ticket.User!.Email).ThenByDescending(ticket => ticket.Id),
            SupportTicketsSortBy.Status => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(ticket => ticket.IsClosed).ThenBy(ticket => ticket.Id)
                : baseQuery.OrderByDescending(ticket => ticket.IsClosed).ThenByDescending(ticket => ticket.Id),
            _ => sortDirection == SortDirection.Asc
                ? baseQuery.OrderBy(ticket => ticket.CreatedAt).ThenBy(ticket => ticket.Id)
                : baseQuery.OrderByDescending(ticket => ticket.CreatedAt).ThenByDescending(ticket => ticket.Id)
        };

        var query = sortedQuery.Select(ticket => new SupportTicketListItemDto(
            ticket.Id,
            ticket.UserId,
            ticket.User!.Email ?? string.Empty,
            ticket.User.Name,
            null,
            ticket.Subject,
            ticket.IsClosed ? SupportTicketStatus.Closed : SupportTicketStatus.Open,
            ticket.CreatedAt,
            ticket.UpdatedAt,
            ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                .Select(message => message.Text)
                .FirstOrDefault() ?? string.Empty,
            ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                .Select(message => (DateTime?)message.CreatedAt)
                .FirstOrDefault(),
            ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                .Select(message => (bool?)message.IsAdminMessage)
                .FirstOrDefault() ?? false));

        return await ToPageAsync(query, pageIndex, pageSize, cancellationToken);
    }

    public async Task<SupportTicketListItemDto?> GetTicketAsync(Guid ticketId, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.support_tickets.get");
        return await DbContext.SupportTickets.AsNoTracking()
            .Where(ticket => ticket.Id == ticketId)
            .Select(ticket => new SupportTicketListItemDto(
                ticket.Id,
                ticket.UserId,
                ticket.User!.Email ?? string.Empty,
                ticket.User.Name,
                null,
                ticket.Subject,
                ticket.IsClosed ? SupportTicketStatus.Closed : SupportTicketStatus.Open,
                ticket.CreatedAt,
                ticket.UpdatedAt,
                ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                    .Select(message => message.Text)
                    .FirstOrDefault() ?? string.Empty,
                ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                    .Select(message => (DateTime?)message.CreatedAt)
                    .FirstOrDefault(),
                ticket.Messages.OrderByDescending(message => message.CreatedAt).ThenByDescending(message => message.Id)
                    .Select(message => (bool?)message.IsAdminMessage)
                    .FirstOrDefault() ?? false))
            .FirstOrDefaultAsync(cancellationToken);
    }

}
