using Microsoft.Extensions.Logging;
using Sizzle.Application.Repositories;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure.Repositories;

public sealed class ApplicationUserRecipeRepository(ApplicationDbContext dbContext, ILogger<ApplicationUserRecipeRepository>? logger = null)
    : Repository<ApplicationUserRecipe>(dbContext, logger), IApplicationUserRecipeRepository
{
}
