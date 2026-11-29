using Microsoft.Extensions.Logging;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class RecipeStepRepository(ApplicationDbContext dbContext, ILogger<RecipeStepRepository>? logger = null)
    : Repository<RecipeStep>(dbContext, logger), IRecipeStepRepository
{
}
