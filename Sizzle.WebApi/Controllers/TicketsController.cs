using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Application.Services.Tickets;
using Sizzle.Domain.Common;
using Sizzle.WebApi.ActionAttributes;
using Sizzle.WebApi.Requests.Tickets;
using Sizzle.WebApi.Services;

namespace Sizzle.WebApi.Controllers;

[Route("api/tickets")]
[Authorize]
public sealed class TicketsController(
    ITicketService ticketService,
    TicketNotificationSender notifications,
    ILogger<BaseController> logger) : BaseController(logger)
{
    /// <summary>Create a support ticket for the current user and tell the admins.</summary>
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
        if (!result.IsSuccess)
        {
            return HandleErrors(result);
        }

        await notifications.TicketCreatedAsync(result.Value!, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result.Value);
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

    /// <summary>Send a message to a support ticket; it is broadcast over SignalR and pushed to the other side.</summary>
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
        var result = await ticketService.SendMessageAsync(GetUserId(), GetUserRoles(), ticketId, request.Text, cancellationToken);
        if (!result.IsSuccess)
        {
            return HandleErrors(result);
        }

        await notifications.MessageSentAsync(result.Value!, cancellationToken);
        return Ok(result.Value);
    }

    /// <summary>Close a support ticket and tell its owner.</summary>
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
        if (!result.IsSuccess)
        {
            return HandleErrors(result);
        }

        await notifications.TicketClosedAsync(ticketId, GetUserId(), cancellationToken);
        return NoContent();
    }
}