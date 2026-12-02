using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Microsoft.AspNetCore.Identity;
using Sizzle.Application.Repositories;
using Sizzle.Application.Services;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Services.Tickets;

public sealed class TicketService(
    ISupportTicketRepository supportTicketRepository,
    ISupportTicketMessageRepository supportTicketMessageRepository,
    IRepository<SupportTicket> supportTicketEntityRepository,
    IRepository<SupportTicketMessage> supportTicketMessageEntityRepository,
    UserManager<ApplicationUser> userManager,
    IFileService fileService,
    IUnitOfWork unitOfWork) : ITicketService
{
    private const int SubjectMaxLength = 200;
    private const int MessageMaxLength = 4000;
    private const string IconFolderName = "icons";

    public async Task<Result<SupportTicketListItemDto>> CreateAsync(Guid userId, string subject, string text,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidSubject(subject))
        {
            return BadRequest<SupportTicketListItemDto>("Subject is required and too long");
        }

        if (!IsValidMessageText(text))
        {
            return BadRequest<SupportTicketListItemDto>("Message text is required and too long");
        }

        var now = DateTime.UtcNow;
        var ticketEntity = new SupportTicket
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Subject = subject.Trim(),
            Status = SupportTicketStatus.Open,
            CreatedAt = now,
            UpdatedAt = now
        };
        var messageEntity = new SupportTicketMessage
        {
            Id = Guid.NewGuid(),
            TicketId = ticketEntity.Id,
            SenderId = userId,
            IsAdminMessage = false,
            Text = text.Trim(),
            CreatedAt = now
        };
        supportTicketEntityRepository.Add(ticketEntity);
        supportTicketMessageEntityRepository.Add(messageEntity);
        await unitOfWork.CommitAsync(cancellationToken);

        var user = await userManager.FindByIdAsync(userId.ToString());
        var userEmail = user?.Email ?? string.Empty;
        var userName = user?.Name ?? string.Empty;
        var ticket = new SupportTicketListItemDto(
            ticketEntity.Id,
            ticketEntity.UserId,
            userEmail,
            userName,
            fileService.GetFileUrl(Path.Combine(IconFolderName, ticketEntity.UserId.ToString())),
            ticketEntity.Subject,
            ticketEntity.Status,
            ticketEntity.CreatedAt,
            ticketEntity.UpdatedAt,
            messageEntity.Text,
            messageEntity.CreatedAt,
            messageEntity.IsAdminMessage);
        return new Result<SupportTicketListItemDto> { Value = ticket };
    }

    public async Task<Result<PageResponse<SupportTicketListItemDto>>> GetTicketsAsync(Guid userId, IEnumerable<string> roles,
        PaginationDto pagination,
        SupportTicketsSortBy sortBy, SortDirection sortDirection, IEnumerable<SupportTicketStatus>? statuses,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = IsAdmin(roles);
        var statusList = statuses?
            .Where(Enum.IsDefined)
            .Distinct()
            .DefaultIfEmpty(SupportTicketStatus.Open)
            .ToList();
        var page = await supportTicketRepository.GetTicketsAsync(isAdmin ? null : userId, pagination.PageIndex, pagination.PageSize,
            sortBy, sortDirection, statusList, cancellationToken);
        return new Result<PageResponse<SupportTicketListItemDto>>
        {
            Value = new PageResponse<SupportTicketListItemDto>
            {
                Data = page.Data.Select(ticket => ticket with
                {
                    ImageUrl = fileService.GetFileUrl(Path.Combine(IconFolderName, ticket.UserId.ToString()))
                }).ToArray(),
                TotalSize = page.TotalSize,
                PageIndex = page.PageIndex,
                PageSize = page.PageSize
            }
        };
    }

    public async Task<Result<SupportTicketListItemDto>> GetTicketAsync(Guid userId, IEnumerable<string> roles, Guid ticketId,
        CancellationToken cancellationToken = default)
    {
        var isAdmin = IsAdmin(roles);
        var ticket = await supportTicketRepository.GetTicketAsync(ticketId, cancellationToken);
        if (ticket == null)
        {
            return new Result<SupportTicketListItemDto>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        if (!isAdmin && ticket.UserId != userId)
        {
            return new Result<SupportTicketListItemDto>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        return new Result<SupportTicketListItemDto>
        {
            Value = ticket with
            {
                ImageUrl = fileService.GetFileUrl(Path.Combine(IconFolderName, ticket.UserId.ToString()))
            }
        };
    }

    public async Task<Result<PageResponse<SupportTicketMessageDto>>> GetMessagesAsync(Guid userId, IEnumerable<string> roles,
        Guid ticketId, PaginationDto pagination,
        SupportTicketMessagesSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default)
    {
        var isAdmin = IsAdmin(roles);
        var ticketEntity = await supportTicketEntityRepository.GetAsync(cancellationToken, ticketId);
        if (ticketEntity == null)
        {
            return new Result<PageResponse<SupportTicketMessageDto>>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        if (!isAdmin && ticketEntity.UserId != userId)
        {
            return new Result<PageResponse<SupportTicketMessageDto>>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        var page = await supportTicketMessageRepository.GetTicketMessagesAsync(ticketId, pagination.PageIndex, pagination.PageSize,
            sortBy, sortDirection, cancellationToken);
        return new Result<PageResponse<SupportTicketMessageDto>>
        {
            Value = new PageResponse<SupportTicketMessageDto>
            {
                Data = page.Data.Select(message => message with
                {
                    SenderImageUrl = fileService.GetFileUrl(Path.Combine(IconFolderName, message.SenderId.ToString()))
                }).ToArray(),
                TotalSize = page.TotalSize,
                PageIndex = page.PageIndex,
                PageSize = page.PageSize
            }
        };
    }

    public async Task<Result<SupportTicketMessageDto>> SendMessageAsync(Guid userId, IEnumerable<string> roles,
        Guid ticketId, string text,
        CancellationToken cancellationToken = default)
    {
        if (!IsValidMessageText(text))
        {
            return BadRequest<SupportTicketMessageDto>("Message text is required and too long");
        }

        var isAdmin = IsAdmin(roles);
        var ticketEntity = await supportTicketEntityRepository.GetAsync(cancellationToken, ticketId);
        if (ticketEntity == null)
        {
            return new Result<SupportTicketMessageDto>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        if (!isAdmin && ticketEntity.UserId != userId)
        {
            return new Result<SupportTicketMessageDto>
            {
                Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }]
            };
        }

        if (ticketEntity.IsClosed)
        {
            return BadRequest<SupportTicketMessageDto>("Ticket is closed");
        }

        var now = DateTime.UtcNow;
        var messageEntity = new SupportTicketMessage
        {
            Id = Guid.NewGuid(),
            TicketId = ticketId,
            SenderId = userId,
            IsAdminMessage = isAdmin,
            Text = text.Trim(),
            CreatedAt = now
        };
        ticketEntity.UpdatedAt = now;
        supportTicketMessageEntityRepository.Add(messageEntity);
        await unitOfWork.CommitAsync(cancellationToken);

        var sender = await userManager.FindByIdAsync(userId.ToString());
        var senderEmail = sender?.Email ?? string.Empty;
        var senderName = sender?.Name ?? string.Empty;
        return new Result<SupportTicketMessageDto>
        {
            Value = new SupportTicketMessageDto(
                messageEntity.Id,
                messageEntity.TicketId,
                messageEntity.SenderId,
                senderEmail,
            senderName,
                fileService.GetFileUrl(Path.Combine(IconFolderName, messageEntity.SenderId.ToString())),
                messageEntity.IsAdminMessage,
                messageEntity.Text,
                messageEntity.CreatedAt)
        };
    }

    public async Task<Result> CloseAsync(Guid userId, IEnumerable<string> roles, Guid ticketId, CancellationToken cancellationToken = default)
    {
        if (!IsAdmin(roles))
        {
            return new Result
            {
                Errors = [new Error { Key = ErrorKey.Forbidden, Message = "Admin access required" }]
            };
        }

        var ticketEntity = await supportTicketEntityRepository.GetAsync(cancellationToken, ticketId);
        if (ticketEntity == null)
        {
            return new Result { Errors = [new Error { Key = ErrorKey.NotFound, Message = "Ticket not found" }] };
        }

        ticketEntity.Status = SupportTicketStatus.Closed;
        ticketEntity.UpdatedAt = DateTime.UtcNow;
        await unitOfWork.CommitAsync(cancellationToken);
        return new Result();
    }

    private static bool IsAdmin(IEnumerable<string> roles) =>
        roles.Any(role => string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase));

    private static bool IsValidSubject(string subject) =>
        !string.IsNullOrWhiteSpace(subject) && subject.Trim().Length <= SubjectMaxLength;

    private static bool IsValidMessageText(string text) =>
        !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= MessageMaxLength;

    private static Result<T> BadRequest<T>(string message) => new()
    {
        Errors = [new Error { Key = ErrorKey.BadRequest, Message = message }]
    };
}