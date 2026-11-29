using Microsoft.Extensions.Logging;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class RecipeIngredientRepository(ApplicationDbContext dbContext, ILogger<RecipeIngredientRepository>? logger = null)
    : Repository<RecipeIngredient>(dbContext, logger), IRecipeIngredientRepository
{
}
