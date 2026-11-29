using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Monetization;
using Sizzle.Domain.Entities;

namespace Sizzle.Application.Repositories;

public interface IAdEarningRepository
{
    Task<PageResponse<AdEarning>> GetByUserAsync(Guid userId, int pageIndex, int pageSize, CancellationToken cancellationToken = default);

    Task<PageResponse<AdEarningListItemDto>> GetAdEarningsAsync(int pageIndex, int pageSize,
        string? search, AdEarningsSortBy sortBy, SortDirection sortDirection, CancellationToken cancellationToken = default);
}
