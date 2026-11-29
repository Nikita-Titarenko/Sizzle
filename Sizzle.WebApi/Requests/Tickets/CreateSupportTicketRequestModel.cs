using System.ComponentModel.DataAnnotations;

namespace Sizzle.WebApi.Requests.Tickets;

public sealed class CreateSupportTicketRequestModel
{
    private const int SubjectMaxLength = 200;
    private const int MessageMaxLength = 4000;

    [Required]
    [StringLength(SubjectMaxLength, MinimumLength = 1)]
    public required string Subject { get; init; }

    [Required]
    [StringLength(MessageMaxLength, MinimumLength = 1)]
    public required string Text { get; init; }
}
