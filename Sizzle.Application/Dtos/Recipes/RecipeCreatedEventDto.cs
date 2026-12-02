namespace Sizzle.Application.Dtos.Recipes;

public sealed record RecipeCreatedEventDto(Guid RecipeId, Guid AuthorId, DateTime CreatedAt);

