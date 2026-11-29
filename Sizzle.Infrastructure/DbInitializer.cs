using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Sizzle.Application.Dtos.Base;
using Sizzle.Application.Dtos.Categories;
using Sizzle.Application.Dtos.Ingredients;
using Sizzle.Domain.Common;
using Sizzle.Domain.Entities;

namespace Sizzle.Infrastructure;

public static class DbInitializer
{
    private static readonly IReadOnlyList<SeedUser> SeedUsers =
    [
        new("nikitatitarenko81@gmail.com", "Mykyta", "77228J0nik"),
        new("J0nathan550@gmail.com", "J0nathan550", "77228J0nik")
    ];

    public static async Task InitializeAsync(ApplicationDbContext context,
        UserManager<ApplicationUser>? userManager = null,
        RoleManager<IdentityRole<Guid>>? roleManager = null)
    {
        await InitializeDefaultIngredientsAsync(context);
        await InitializeDefaultCategoriesAsync(context);
        await InitializeAdminUsersAsync(userManager, roleManager);
    }

    private static async Task InitializeAdminUsersAsync(UserManager<ApplicationUser>? userManager,
        RoleManager<IdentityRole<Guid>>? roleManager)
    {
        if (userManager == null || roleManager == null)
        {
            return;
        }

        var role = await roleManager.FindByNameAsync(RoleNames.Admin);
        if (role == null)
        {
            var createRoleResult = await roleManager.CreateAsync(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = RoleNames.Admin,
                NormalizedName = RoleNames.Admin.ToUpperInvariant()
            });
            if (!createRoleResult.Succeeded)
            {
                throw new InvalidOperationException($"Failed to seed role '{RoleNames.Admin}': {string.Join(", ", createRoleResult.Errors.Select(error => error.Description))}");
            }
        }

        foreach (var seedUser in SeedUsers)
        {
            var user = await userManager.FindByEmailAsync(seedUser.Email);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = seedUser.Email,
                    Email = seedUser.Email,
                    Name = seedUser.Name,
                    EmailConfirmed = true
                };

                var createUserResult = await userManager.CreateAsync(user, seedUser.Password);
                if (!createUserResult.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to seed user '{seedUser.Email}': {string.Join(", ", createUserResult.Errors.Select(error => error.Description))}");
                }
            }
            else
            {
                var isChanged = false;
                if (!string.Equals(user.Name, seedUser.Name, StringComparison.Ordinal))
                {
                    user.Name = seedUser.Name;
                    isChanged = true;
                }

                if (!string.Equals(user.UserName, seedUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    user.UserName = seedUser.Email;
                    isChanged = true;
                }

                if (!string.Equals(user.Email, seedUser.Email, StringComparison.OrdinalIgnoreCase))
                {
                    user.Email = seedUser.Email;
                    isChanged = true;
                }

                if (!user.EmailConfirmed)
                {
                    user.EmailConfirmed = true;
                    isChanged = true;
                }

                if (isChanged)
                {
                    var updateUserResult = await userManager.UpdateAsync(user);
                    if (!updateUserResult.Succeeded)
                    {
                        throw new InvalidOperationException($"Failed to update seeded user '{seedUser.Email}': {string.Join(", ", updateUserResult.Errors.Select(error => error.Description))}");
                    }
                }

                if (!await userManager.CheckPasswordAsync(user, seedUser.Password))
                {
                    if (await userManager.HasPasswordAsync(user))
                    {
                        var removePasswordResult = await userManager.RemovePasswordAsync(user);
                        if (!removePasswordResult.Succeeded)
                        {
                            throw new InvalidOperationException($"Failed to remove password for seeded user '{seedUser.Email}': {string.Join(", ", removePasswordResult.Errors.Select(error => error.Description))}");
                        }
                    }

                    var addPasswordResult = await userManager.AddPasswordAsync(user, seedUser.Password);
                    if (!addPasswordResult.Succeeded)
                    {
                        throw new InvalidOperationException($"Failed to set password for seeded user '{seedUser.Email}': {string.Join(", ", addPasswordResult.Errors.Select(error => error.Description))}");
                    }
                }
            }

            if (!await userManager.IsInRoleAsync(user, RoleNames.Admin))
            {
                var addToRoleResult = await userManager.AddToRoleAsync(user, RoleNames.Admin);
                if (!addToRoleResult.Succeeded)
                {
                    throw new InvalidOperationException($"Failed to add role '{RoleNames.Admin}' to seeded user '{seedUser.Email}': {string.Join(", ", addToRoleResult.Errors.Select(error => error.Description))}");
                }
            }
        }
    }

    private static async Task InitializeDefaultIngredientsAsync(ApplicationDbContext context)
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourcePrefix = "Sizzle.Infrastructure.InitialData.ingredients";
        var resources = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(resourcePrefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal))
            .ToArray();

        var baseResource = $"{resourcePrefix}.json";
        if (!resources.Contains(baseResource))
        {
            throw new InvalidOperationException($"Resource '{baseResource}' not found.");
        }

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        await using var baseStream = assembly.GetManifestResourceStream(baseResource)!;
        var ingredients = await JsonSerializer.DeserializeAsync<List<IngredientSeed>>(baseStream, options)
            ?? throw new InvalidOperationException($"Resource '{baseResource}' is empty.");
        var seedIds = ingredients.Select(i => i.Id).ToHashSet();
        if (seedIds.Count != ingredients.Count)
        {
            throw new InvalidOperationException($"Resource '{baseResource}' contains duplicate ingredient ids.");
        }

        if (ingredients.Any(i => i.Id == Guid.Empty || !Enum.IsDefined(i.Unit) || i.Calories is null or < 0))
        {
            throw new InvalidOperationException($"Resource '{baseResource}' contains invalid ingredient data.");
        }

        var existingIngredients = await context.Ingredients.ToListAsync();
        var existingById = existingIngredients.ToDictionary(i => i.Id);
        var newIngredients = ingredients
            .Where(i => !existingById.ContainsKey(i.Id))
            .Select(i => new Ingredient { Id = i.Id, IsBasic = i.IsBasic, ParentId = i.ParentId, Unit = i.Unit, Calories = i.Calories!.Value });
        await context.Ingredients.AddRangeAsync(newIngredients);

        foreach (var seed in ingredients)
        {
            if (existingById.TryGetValue(seed.Id, out var ingredient))
            {
                ingredient.IsBasic = seed.IsBasic;
                ingredient.Unit = seed.Unit;
                ingredient.Calories = seed.Calories!.Value;
            }
        }

        var existingTranslations = (await context.IngredientTranslations
            .Select(t => new { t.IngredientId, t.LanguageCode })
            .ToListAsync())
            .Select(t => (t.IngredientId, t.LanguageCode))
            .ToHashSet();

        foreach (var resource in resources.Where(name => name != baseResource))
        {
            var languageCode = resource[(resourcePrefix.Length + 1)..^".json".Length];
            if (string.IsNullOrWhiteSpace(languageCode) || languageCode.Contains('.'))
            {
                continue;
            }

            await using var stream = assembly.GetManifestResourceStream(resource)!;
            var translations = await JsonSerializer.DeserializeAsync<List<TranslationSeed>>(stream, options)
                ?? throw new InvalidOperationException($"Resource '{resource}' is empty.");

            foreach (var translation in translations)
            {
                if (!seedIds.Contains(translation.Id))
                {
                    throw new InvalidOperationException($"Unknown ingredient '{translation.Id}' in resource '{resource}'.");
                }

                if (string.IsNullOrWhiteSpace(translation.Name))
                {
                    throw new InvalidOperationException($"Missing ingredient name for '{translation.Id}' in resource '{resource}'.");
                }

                if (existingTranslations.Add((translation.Id, languageCode)))
                {
                    context.IngredientTranslations.Add(new IngredientTranslation
                    {
                        IngredientId = translation.Id,
                        LanguageCode = languageCode,
                        Name = translation.Name
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }

    private static async Task InitializeDefaultCategoriesAsync(ApplicationDbContext context)
    {
        var assembly = Assembly.GetExecutingAssembly();
        const string resourcePrefix = "Sizzle.Infrastructure.InitialData.categories";
        var resources = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(resourcePrefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal))
            .ToArray();

        var baseResource = $"{resourcePrefix}.json";
        if (!resources.Contains(baseResource))
        {
            throw new InvalidOperationException($"Resource '{baseResource}' not found.");
        }

        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        await using var baseStream = assembly.GetManifestResourceStream(baseResource)!;
        var categories = await JsonSerializer.DeserializeAsync<List<CategorySeed>>(baseStream, options)
            ?? throw new InvalidOperationException($"Resource '{baseResource}' is empty.");
        var seedIds = categories.Select(category => category.Id).ToHashSet();
        if (seedIds.Contains(Guid.Empty) || seedIds.Count != categories.Count)
        {
            throw new InvalidOperationException($"Resource '{baseResource}' contains invalid or duplicate category ids.");
        }

        var existingIds = await context.Categories.Select(category => category.Id).ToHashSetAsync();
        await context.Categories.AddRangeAsync(categories.Where(category => !existingIds.Contains(category.Id))
            .Select(category => new Category { Id = category.Id }));

        var existingTranslations = (await context.CategoryTranslations
            .Select(translation => new { translation.CategoryId, translation.LanguageCode })
            .ToListAsync())
            .Select(translation => (translation.CategoryId, translation.LanguageCode))
            .ToHashSet();

        foreach (var resource in resources.Where(name => name != baseResource))
        {
            var languageCode = resource[(resourcePrefix.Length + 1)..^".json".Length];
            if (string.IsNullOrWhiteSpace(languageCode) || languageCode.Contains('.'))
            {
                continue;
            }

            await using var stream = assembly.GetManifestResourceStream(resource)!;
            var translations = await JsonSerializer.DeserializeAsync<List<TranslationSeed>>(stream, options)
                ?? throw new InvalidOperationException($"Resource '{resource}' is empty.");
            if (translations.Count != seedIds.Count || translations.Select(t => t.Id).Distinct().Count() != seedIds.Count)
            {
                throw new InvalidOperationException($"Resource '{resource}' must contain each category once.");
            }

            foreach (var translation in translations)
            {
                if (!seedIds.Contains(translation.Id) || string.IsNullOrWhiteSpace(translation.Name))
                {
                    throw new InvalidOperationException($"Invalid category translation in resource '{resource}'.");
                }

                if (existingTranslations.Add((translation.Id, languageCode)))
                {
                    context.CategoryTranslations.Add(new CategoryTranslation
                    {
                        CategoryId = translation.Id,
                        LanguageCode = languageCode,
                        Name = translation.Name
                    });
                }
            }
        }

        await context.SaveChangesAsync();
    }

    private sealed record SeedUser(string Email, string Name, string Password);
}
