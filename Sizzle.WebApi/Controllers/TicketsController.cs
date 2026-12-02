using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Application.Repositories;
using Sizzle.Application.Services.Tickets;
using Sizzle.Domain.Common;
using Sizzle.WebApi.ActionAttributes;
using Sizzle.WebApi.Hubs;
using Sizzle.WebApi.Requests.Tickets;

namespace Sizzle.WebApi.Controllers;

[Route("api/tickets")]
[Authorize]
public sealed class TicketsController(
    ITicketService ticketService,
    ISupportTicketRepository supportTicketRepository,
    IHubContext<SupportTicketsHub> hubContext,
    ILogger<BaseController> logger) : BaseController(logger)
{
    /// <summary>Create a support ticket for the current user.</summary>
    /// <remarks>
    /// <para>ErrorKey.BadRequest — invalid subject or message text.</para>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// </remarks>
    [AllowBanned]
    [HttpPost]
    [ProducesResponseType(typeof(SupportTicketListItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<SupportTicketListItemDto>> Create([FromBody] CreateSupportTicketRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await ticketService.CreateAsync(GetUserId(), request.Subject, request.Text, cancellationToken);
        return result.IsSuccess ? StatusCode(StatusCodes.Status201Created, result.Value) : HandleErrors(result);
    }

    /// <summary>Get a paged list of tickets available to the current user.</summary>
    /// <remarks>
    /// <para>Regular users see their own tickets, admins see all tickets.</para>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// </remarks>
    [AllowBanned]
    [HttpGet]
    [ProducesResponseType(typeof(PageResponse<SupportTicketListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PageResponse<SupportTicketListItemDto>>> GetTickets([FromQuery] TicketsRequestModel request,
        CancellationToken cancellationToken)
    {
        var result = await ticketService.GetTicketsAsync(GetUserId(), GetUserRoles(), ToPagination(request), request.SortBy,
            request.SortDirection, request.Statuses,
            cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    [AllowBanned]
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(SupportTicketListItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketListItemDto>> GetTicket(Guid id, CancellationToken cancellationToken)
    {
        var result = await ticketService.GetTicketAsync(GetUserId(), GetUserRoles(), id, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    /// <summary>Get a paged message history for a ticket.</summary>
    /// <remarks>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.NotFound — the ticket does not exist or is not available to the current user (404).</para>
    /// </remarks>
    [AllowBanned]
    [HttpGet("{ticketId:guid}/messages")]
    [ProducesResponseType(typeof(PageResponse<SupportTicketMessageDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PageResponse<SupportTicketMessageDto>>> GetMessages(Guid ticketId,
        [FromQuery] TicketMessagesRequestModel request, CancellationToken cancellationToken)
    {
        var result = await ticketService.GetMessagesAsync(GetUserId(), GetUserRoles(), ticketId, ToPagination(request), request.SortBy,
            request.SortDirection, cancellationToken);
        return result.IsSuccess ? Ok(result.Value) : HandleErrors(result);
    }

    /// <summary>Send a message to a support ticket and broadcast it over SignalR.</summary>
    /// <remarks>
    /// <para>ErrorKey.BadRequest — empty message or invalid request data.</para>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.NotFound — the ticket does not exist or is not available to the current user (404).</para>
    /// </remarks>
    [AllowBanned]
    [HttpPost("{ticketId:guid}/messages")]
    [ProducesResponseType(typeof(SupportTicketMessageDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportTicketMessageDto>> SendMessage(Guid ticketId,
        [FromBody] SupportTicketMessageRequestModel request, CancellationToken cancellationToken)
    {
        var roles = GetUserRoles();
        var result = await ticketService.SendMessageAsync(GetUserId(), roles, ticketId, request.Text, cancellationToken);
        if (!result.IsSuccess)
        {
            return HandleErrors(result);
        }

        var groupName = SupportTicketsHub.GetTicketGroupName(ticketId);
        await hubContext.Clients.Group(groupName).SendAsync(SupportTicketsHub.TicketMessageMethodName, result.Value, cancellationToken);
        if (roles.Any(role => string.Equals(role, RoleNames.Admin, StringComparison.OrdinalIgnoreCase)))
        {
            var ticket = await supportTicketRepository.GetTicketAsync(ticketId, cancellationToken);
            if (ticket != null)
            {
                await hubContext.Clients.User(ticket.UserId.ToString())
                    .SendAsync(SupportTicketsHub.TicketMessageMethodName, result.Value, cancellationToken);
            }
        }

        return Ok(result.Value);
    }

    /// <summary>Close a support ticket.</summary>
    /// <remarks>
    /// <para>ErrorKey.Incorrect — missing or invalid JWT (401).</para>
    /// <para>ErrorKey.Forbidden — the current user cannot close this ticket (403).</para>
    /// <para>ErrorKey.NotFound — the ticket does not exist (404).</para>
    /// </remarks>
    [HttpPost("{ticketId:guid}/close")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(List<Error>), StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Close(Guid ticketId, CancellationToken cancellationToken)
    {
        var result = await ticketService.CloseAsync(GetUserId(), GetUserRoles(), ticketId, cancellationToken);
        return result.IsSuccess ? NoContent() : HandleErrors(result);
    }
}