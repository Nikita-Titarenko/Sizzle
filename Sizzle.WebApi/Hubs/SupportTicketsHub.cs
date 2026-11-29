using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace Sizzle.WebApi.Hubs;

[Authorize]
public sealed class SupportTicketsHub : Hub
{
    public const string TicketMessageMethodName = "TicketMessageReceived";

    public static string GetTicketGroupName(Guid ticketId) => $"ticket:{ticketId:D}";

    public async Task JoinTicket(Guid ticketId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GetTicketGroupName(ticketId));
    }

    public async Task LeaveTicket(Guid ticketId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GetTicketGroupName(ticketId));
    }
}