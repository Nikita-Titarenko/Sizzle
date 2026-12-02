using Microsoft.AspNetCore.Identity;

namespace Sizzle.Domain.Entities;

public class ApplicationUser : IdentityUser<Guid>
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? StripeConnectedAccountId { get; set; }

    public bool IsStripeProfileConfigured { get; set; }

    public DateTime? StripeProfileConfiguredAt { get; set; }

    public int PaidAdViewCount { get; set; }

    public string? VerificationCode { get; set; }

    public bool IsBannedForever { get; set; }

    public DateTime? BannedUntilUtc { get; set; }

    public string? BanReason { get; set; }

    public ICollection<Recipe> Recipes { get; set; } = [];

    public ICollection<ApplicationUserRecipe> ApplicationUserRecipes { get; set; } = [];

    public ICollection<Comment> Comments { get; set; } = [];

    public ICollection<UserFollower> Followers { get; set; } = [];

    public ICollection<UserFollower> Following { get; set; } = [];

    public ICollection<SubscriptionOrder> SubscriptionOrders { get; set; } = [];

    public ICollection<AdEarning> AdEarnings { get; set; } = [];

    public ICollection<SupportTicket> SupportTickets { get; set; } = [];

    public ICollection<SupportTicketMessage> SupportTicketMessages { get; set; } = [];
}

