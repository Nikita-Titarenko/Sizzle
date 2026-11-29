using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Monetization;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class AdEarningRepository(ApplicationDbContext dbContext, ILogger<AdEarningRepository>? logger = null)
    : BaseRepository(dbContext), IAdEarningRepository
{
    private readonly ILogger<AdEarningRepository> logger = logger ?? NullLogger<AdEarningRepository>.Instance;

    public async Task<PageResponse<AdEarning>> GetByUserAsync(Guid userId, int pageIndex, int pageSize, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.ad_earnings.get_by_user");
        var query = DbContext.AdEarnings.AsNoTracking().Where(earning => earning.UserId == userId)
            .OrderByDescending(earning => earning.CreatedAt)
            .ThenBy(earning => earning.Id);
        return await ToPageAsync(query, pageIndex, pageSize, cancellationToken);
    }

    public async Task<PageResponse<AdEarningListItemDto>> GetAdEarningsAsync(int pageIndex, int pageSize,
        string? search, AdEarningsSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("db.ad_earnings.get_admin_page");
        IQueryable<AdEarning> query = DbContext.AdEarnings.AsNoTracking();

        var searchValue = search?.Trim();
        if (!string.IsNullOrWhiteSpace(searchValue))
        {
            var hasEarningId = Guid.TryParse(searchValue, out var earningId);
            var hasUserId = Guid.TryParse(searchValue, out var userId);
            var hasAmount = decimal.TryParse(searchValue, out var amount);
            var hasAdViewCount = int.TryParse(searchValue, out var adViewCount);

            query = query.Where(earning =>
                (hasEarningId && earning.Id == earningId)
                || (hasUserId && earning.UserId == userId)
                || (hasAmount && earning.Amount == amount)
                || (hasAdViewCount && earning.AdViewCount == adViewCount)
                || (earning.User.Email != null && earning.User.Email.Contains(searchValue))
                || earning.Currency.Contains(searchValue)
                || earning.StripeTransferId.Contains(searchValue));
        }

        query = sortBy switch
        {
            AdEarningsSortBy.Amount => sortDirection == SortDirection.Asc
                ? query.OrderBy(earning => earning.Amount).ThenBy(earning => earning.Id)
                : query.OrderByDescending(earning => earning.Amount).ThenByDescending(earning => earning.Id),
            AdEarningsSortBy.AdViewCount => sortDirection == SortDirection.Asc
                ? query.OrderBy(earning => earning.AdViewCount).ThenBy(earning => earning.Id)
                : query.OrderByDescending(earning => earning.AdViewCount).ThenByDescending(earning => earning.Id),
            AdEarningsSortBy.UserEmail => sortDirection == SortDirection.Asc
                ? query.OrderBy(earning => earning.User.Email).ThenBy(earning => earning.Id)
                : query.OrderByDescending(earning => earning.User.Email).ThenByDescending(earning => earning.Id),
            _ => sortDirection == SortDirection.Asc
                ? query.OrderBy(earning => earning.CreatedAt).ThenBy(earning => earning.Id)
                : query.OrderByDescending(earning => earning.CreatedAt).ThenByDescending(earning => earning.Id)
        };

        return await ToPageAsync(query.Select(earning => new AdEarningListItemDto(
            earning.Id,
            earning.UserId,
            earning.User.Email ?? string.Empty,
            earning.AdViewCount,
            earning.Amount,
            earning.Currency,
            earning.StripeTransferId,
            earning.CreatedAt)), pageIndex, pageSize, cancellationToken);
    }
}
