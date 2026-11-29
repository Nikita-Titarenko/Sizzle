using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Recipes;
using Sizzle.WebApi.Requests.Base;

namespace Sizzle.WebApi.Requests.Recipes;

public class GetRecipesRequestModel : PaginationRequestModel
{
    public Guid? UserId { get; init; }

    public RecipesSortBy SortBy { get; init; } = RecipesSortBy.LikeCount;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public GetRecipeIngredientRequestModel[] Ingredients { get; init; } = [];

    public Guid[] CategoryIds { get; init; } = [];

    public new string? Search { get; init; }
}