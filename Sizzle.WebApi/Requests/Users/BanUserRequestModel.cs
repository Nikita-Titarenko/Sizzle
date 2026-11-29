using System.ComponentModel.DataAnnotations;

namespace Sizzle.WebApi.Requests.Users;

public sealed class BanUserRequestModel
{
    [Range(1, int.MaxValue)]
    public int? Days { get; init; }

    [Required]
    public string Reason { get; init; } = string.Empty;
}
