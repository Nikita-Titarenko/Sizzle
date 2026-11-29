using Microsoft.EntityFrameworkCore;
using Sizzle.Application.Dtos;
using Sizzle.Application.Dtos.Base;

namespace Sizzle.Infrastructure.Repositories;

public abstract class BaseRepository(ApplicationDbContext dbContext)
{
    protected ApplicationDbContext DbContext { get; } = dbContext;

    protected static async Task<PageResponse<T>> ToPageAsync<T>(IQueryable<T> query, int pageIndex, int pageSize,
        CancellationToken cancellationToken)
    {
        var totalSize = await query.CountAsync(cancellationToken);
        var offset = (long)pageIndex * pageSize;
        if (offset > int.MaxValue)
        {
            return new PageResponse<T>
            {
                Data = [],
                TotalSize = totalSize,
                PageIndex = pageIndex,
                PageSize = pageSize
            };
        }

        var data = await query.Skip((int)offset).Take(pageSize).ToArrayAsync(cancellationToken);
        return new PageResponse<T>
        {
            Data = data,
            TotalSize = totalSize,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }
}
