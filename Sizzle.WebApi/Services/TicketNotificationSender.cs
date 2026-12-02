using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Sizzle.Application.Dtos.Tickets;
using Sizzle.Application.Repositories;
using Sizzle.Application.Services.Notifications;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;
using Sizzle.WebApi.Hubs;

namespace Sizzle.WebApi.Services;

/// <summary>
/// Tells the other side of a support ticket that something happened: live over SignalR (open pages and
/// screens) and as a push notification to their phones. Users hear about admin replies and closed tickets;
/// admins hear about new tickets and user messages.
/// </summary>
public class TicketNotificationSender(
    ISupportTicketRepository supportTicketRepository,
    IDeviceTokenRepository deviceTokenRepository,
    IRepository<DeviceToken> deviceTokenEntityRepository,
    IUnitOfWork unitOfWork,
    UserManager<ApplicationUser> userManager,
    IHubContext<SupportTicketsHub> hubContext,
    IPushNotificationSender pushNotificationSender,
    ILogger<TicketNotificationSender> logger)
{
    public const string TicketCreatedType = "ticket_created";
    public const string TicketMessageType = "ticket_message";
    public const string TicketClosedType = "ticket_closed";

    /// <summary>Push previews are cut to this many characters; the app loads the full text.</summary>
    private const int PreviewLength = 180;

    public async Task TicketCreatedAsync(SupportTicketListItemDto ticket, CancellationToken cancellationToken = default)
    {
        try
        {
            await hubContext.Clients.Group(SupportTicketsHub.AdminsGroupName)
                .SendAsync(SupportTicketsHub.TicketUpdatedMethodName, ticket, cancellationToken);

            var adminIds = await GetAdminIdsAsync(except: ticket.UserId);
            await PushAsync(adminIds, new Dictionary<string, string>
            {
                ["type"] = TicketCreatedType,
                ["ticketId"] = ticket.Id.ToString(),
                ["subject"] = ticket.Subject,
                ["senderName"] = ticket.UserName,
                ["text"] = Preview(ticket.LastMessageText)
            }, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to notify admins about ticket {TicketId}", ticket.Id);
        }
    }

    public async Task MessageSentAsync(SupportTicketMessageDto message, CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await supportTicketRepository.GetTicketAsync(message.TicketId, cancellationToken);
            if (ticket == null)
            {
                return;
            }

            // Everyone with the chat open, the ticket owner on any page, and admins watching the ticket list.
            // A client can get the same message twice (room + user/admins); it de-duplicates by id.
            await hubContext.Clients.Group(SupportTicketsHub.GetTicketGroupName(message.TicketId))
                .SendAsync(SupportTicketsHub.TicketMessageMethodName, message, cancellationToken);
            await hubContext.Clients.User(ticket.UserId.ToString())
                .SendAsync(SupportTicketsHub.TicketMessageMethodName, message, cancellationToken);
            await hubContext.Clients.Group(SupportTicketsHub.AdminsGroupName)
                .SendAsync(SupportTicketsHub.TicketMessageMethodName, message, cancellationToken);

            var recipients = message.IsAdminMessage
                ? ticket.UserId == message.SenderId ? [] : [ticket.UserId]
                : await GetAdminIdsAsync(except: message.SenderId);
            await PushAsync(recipients, new Dictionary<string, string>
            {
                ["type"] = TicketMessageType,
                ["ticketId"] = message.TicketId.ToString(),
                ["messageId"] = message.Id.ToString(),
                ["subject"] = ticket.Subject,
                ["senderName"] = message.SenderName,
                ["isAdminMessage"] = message.IsAdminMessage ? "true" : "false",
                ["text"] = Preview(message.Text)
            }, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to notify about message {MessageId} in ticket {TicketId}", message.Id,
                message.TicketId);
        }
    }

    public async Task TicketClosedAsync(Guid ticketId, Guid closedBy, CancellationToken cancellationToken = default)
    {
        try
        {
            var ticket = await supportTicketRepository.GetTicketAsync(ticketId, cancellationToken);
            if (ticket == null)
            {
                return;
            }

            var payload = new { TicketId = ticketId };
            await hubContext.Clients.Group(SupportTicketsHub.GetTicketGroupName(ticketId))
                .SendAsync(SupportTicketsHub.TicketClosedMethodName, payload, cancellationToken);
            await hubContext.Clients.User(ticket.UserId.ToString())
                .SendAsync(SupportTicketsHub.TicketClosedMethodName, payload, cancellationToken);
            await hubContext.Clients.Group(SupportTicketsHub.AdminsGroupName)
                .SendAsync(SupportTicketsHub.TicketClosedMethodName, payload, cancellationToken);

            if (ticket.UserId != closedBy)
            {
                await PushAsync([ticket.UserId], new Dictionary<string, string>
                {
                    ["type"] = TicketClosedType,
                    ["ticketId"] = ticketId.ToString(),
                    ["subject"] = ticket.Subject
                }, cancellationToken);
            }
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Failed to notify about closed ticket {TicketId}", ticketId);
        }
    }

    private async Task<IReadOnlyCollection<Guid>> GetAdminIdsAsync(Guid except)
    {
        var admins = await userManager.GetUsersInRoleAsync(RoleNames.Admin);
        return admins.Select(admin => admin.Id).Where(id => id != except).ToArray();
    }

    /// <summary>Sends a data message (the app writes the text in the user's language) and forgets dead tokens.</summary>
    private async Task PushAsync(IReadOnlyCollection<Guid> userIds, Dictionary<string, string> data,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return;
        }

        var tokens = await deviceTokenRepository.GetTokensAsync(userIds, cancellationToken);
        if (tokens.Count == 0)
        {
            return;
        }

        var invalidTokens = await pushNotificationSender.SendAsync(tokens, data, cancellationToken);
        if (invalidTokens.Count == 0)
        {
            return;
        }

        foreach (var invalidToken in invalidTokens)
        {
            var deviceToken = await deviceTokenRepository.GetAsync(invalidToken, cancellationToken);
            if (deviceToken != null)
            {
                deviceTokenEntityRepository.Remove(deviceToken);
            }
        }

        await unitOfWork.CommitAsync(cancellationToken);
    }

    private static string Preview(string text) =>
        text.Length <= PreviewLength ? text : string.Concat(text.AsSpan(0, PreviewLength), "…");
}
