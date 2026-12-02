using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Sizzle.Domain.Common;
using Sizzle.WebApi.ActionAttributes;

namespace Sizzle.WebApi.Hubs;

/// <summary>Live ticket chat. Banned users may connect: support is how they appeal a ban.</summary>
[Authorize]
[AllowBanned]
public sealed class SupportTicketsHub : Hub
{
    public const string TicketMessageMethodName = "TicketMessageReceived";
    public const string TicketUpdatedMethodName = "TicketUpdated";
    public const string TicketClosedMethodName = "TicketClosed";

    /// <summary>Every admin connection joins this group, to hear about new tickets and user messages.</summary>
    public const string AdminsGroupName = "admins";

    public static string GetTicketGroupName(Guid ticketId) => $"ticket:{ticketId:D}";

    public override async Task OnConnectedAsync()
    {
        var isAdmin = Context.User?.Claims.Any(claim =>
            (claim.Type == ClaimTypes.Role || claim.Type == "role")
            && string.Equals(claim.Value, RoleNames.Admin, StringComparison.OrdinalIgnoreCase)) == true;
        if (isAdmin)
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroupName);
        }

        await base.OnConnectedAsync();
    }

    public async Task JoinTicket(Guid ticketId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GetTicketGroupName(ticketId));
    }

    public async Task LeaveTicket(Guid ticketId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetTicketGroupName(ticketId));
    }
}
