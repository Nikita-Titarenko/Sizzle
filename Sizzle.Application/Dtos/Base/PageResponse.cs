namespace Sizzle.Application.Dtos.Base;

public class PageResponse<T>
{
    public IReadOnlyList<T> Data { get; init; } = [];

    public int TotalSize { get; init; }

    public int PageIndex { get; init; }

    public int PageSize { get; init; }
}
