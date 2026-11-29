using System.ComponentModel.DataAnnotations;

namespace Sizzle.WebApi.Requests.Tickets;

public sealed class SupportTicketMessageRequestModel
{
    private const int MessageMaxLength = 4000;

    [Required]
    [StringLength(MessageMaxLength, MinimumLength = 1)]
    public required string Text { get; init; }
}
