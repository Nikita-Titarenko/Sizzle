using Sizzle.Domain.Entities;
using Sizzle.Infrastructure.Repositories;

namespace Sizzle.Infrastructure.Tests.Repositories;

public class SubscriptionOrderRepositoryTests : InMemoryRepositoryTest
{
    private static readonly DateTime Now = new(2026, 11, 22, 12, 0, 0, DateTimeKind.Utc);
    private readonly Guid userId = Guid.NewGuid();

    [Fact]
    public async Task GetPaidByUserAsync_ReturnsOnlyPaidOrdersForUser()
    {
        await using var db = CreateContext();
        await AddOrderAsync(db, SubscriptionPlan.Monthly, paidUntil: Now.AddDays(10));
        await AddOrderAsync(db, SubscriptionPlan.Yearly);
        await AddOrderAsync(db, SubscriptionPlan.HalfYearly, paidUntil: Now.AddDays(15), user: Guid.NewGuid());

        var result = await new SubscriptionOrderRepository(db).GetPaidByUserAsync(userId);

        Assert.Single(result);
        Assert.All(result, item =>
        {
            Assert.Equal(userId, item.UserId);
            Assert.True(item.IsPaid);
        });
    }

    [Fact]
    public async Task GetPaidByUserAsync_ReturnsOrdersSortedByStartsAtDescending()
    {
        await using var db = CreateContext();
        var oldest = await AddOrderAsync(db, SubscriptionPlan.Monthly, paidUntil: Now.AddDays(5));
        var newest = await AddOrderAsync(db, SubscriptionPlan.Yearly, paidUntil: Now.AddDays(30));

        var result = await new SubscriptionOrderRepository(db).GetPaidByUserAsync(userId);

        Assert.Equal(2, result.Count);
        Assert.Equal(newest.Id, result[0].Id);
        Assert.Equal(oldest.Id, result[1].Id);
    }

    private async Task<SubscriptionOrder> AddOrderAsync(
        ApplicationDbContext db, SubscriptionPlan plan, DateTime? paidUntil = null, Guid? user = null)
    {
        var order = new SubscriptionOrder
        {
            Id = Guid.NewGuid(),
            UserId = user ?? userId,
            Plan = plan,
            Amount = 99.99m,
            CreatedAt = Now.AddDays(-40),
            IsPaid = paidUntil != null,
            StartsAt = paidUntil?.AddMonths(-1),
            ExpiresAt = paidUntil
        };
        db.SubscriptionOrders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }
}
