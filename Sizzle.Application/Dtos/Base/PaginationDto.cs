namespace Sizzle.Application.Dtos.Base;

public class PaginationDto
{
    public int PageIndex { get; init; }

    public int PageSize { get; init; } = 10;

    public string? Search { get; init; }
}
