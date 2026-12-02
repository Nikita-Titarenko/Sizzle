using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using MySqlConnector;
using NBomber.CSharp;
using NBomber.Contracts;

var environmentName = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT")
    ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
    ?? "Development";

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .AddJsonFile($"appsettings.{environmentName}.json", optional: true, reloadOnChange: false)
    .Build();

var options = configuration.GetSection(LoadTestsOptions.SectionName).Get<LoadTestsOptions>()
    ?? throw new InvalidOperationException("LoadTests options section is missing.");

var baseUrl = GetRequiredOption(options.BaseUrl, nameof(options.BaseUrl)).TrimEnd('/');
var connectionString = GetRequiredOption(options.ConnectionString, nameof(options.ConnectionString));

using var httpClient = new HttpClient
{
    BaseAddress = new Uri(baseUrl),
    Timeout = TimeSpan.FromSeconds(options.RequestTimeoutSeconds)
};

var categoryId = await GetFirstCategoryIdAsync(httpClient);
var ingredientId = await GetFirstIngredientIdAsync(httpClient);
var users = BuildSeedUsers(options.SeedUsersCount, options.PasswordLength);

await SeedUsersAsync(httpClient, connectionString, users);

var scenario = Scenario.Create("login_create_view", async context =>
{
    var userIndex = (int)(context.InvocationNumber % users.Count);
    var user = users[userIndex];
    var token = string.Empty;

    var loginStep = await Step.Run("login", context, async () =>
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/login")
        {
            Content = JsonContent.Create(new
            {
                user.Email,
                user.Password
            })
        };

        using var response = await httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            return Response.Fail<object>($"login failed: {(int)response.StatusCode}");
        }

        using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        if (!json.RootElement.TryGetProperty("jwtToken", out var tokenElement))
        {
            return Response.Fail<object>("jwtToken is missing in login response");
        }

        var tokenValue = tokenElement.GetString();
        if (string.IsNullOrWhiteSpace(tokenValue))
        {
            return Response.Fail<object>("jwtToken is empty in login response");
        }

        token = tokenValue;
        return Response.Ok();
    });

    if (!loginStep.IsError)
    {
        var createRecipeStep = await Step.Run("create_recipe", context, async () =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/recipes");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Content = BuildCreateRecipeContent(categoryId, ingredientId, user, options);

            using var response = await httpClient.SendAsync(request);
            return response.IsSuccessStatusCode
                ? Response.Ok()
                : Response.Fail<object>($"create recipe failed: {(int)response.StatusCode}");
        });

        if (createRecipeStep.IsError)
        {
            return Response.Fail<object>("create_recipe step failed");
        }

        var getRecipesStep = await Step.Run("get_recipes", context, async () =>
        {
            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"/api/recipes?pageIndex={options.PageIndex}&pageSize={options.RecipesPageSize}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var response = await httpClient.SendAsync(request);
            return response.IsSuccessStatusCode
                ? Response.Ok()
                : Response.Fail<object>($"get recipes failed: {(int)response.StatusCode}");
        });

        if (getRecipesStep.IsError)
        {
            return Response.Fail<object>("get_recipes step failed");
        }

        return Response.Ok();
    }

    return Response.Fail<object>("login step failed");
})
.WithWarmUpDuration(TimeSpan.FromSeconds(options.WarmUpSeconds))
.WithLoadSimulations(
    Simulation.Inject(rate: options.LowRate, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromSeconds(options.StepDurationSeconds)),
    Simulation.Inject(rate: options.MediumRate, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromSeconds(options.StepDurationSeconds)),
    Simulation.Inject(rate: options.HighRate, interval: TimeSpan.FromSeconds(1), during: TimeSpan.FromSeconds(options.StepDurationSeconds))
);

NBomberRunner
    .RegisterScenarios(scenario)
    .Run();

return;

static string GetRequiredOption(string? value, string name)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        throw new InvalidOperationException($"LoadTests option '{name}' is required.");
    }

    return value;
}

static IReadOnlyList<SeedUser> BuildSeedUsers(int count, int passwordLength)
{
    return Enumerable.Range(1, count).Select(index =>
        new SeedUser(
            Email: $"nbomber.user{index:D4}@sizzle.test",
            Name: $"NBomber User {index:D4}",
            Password: $"Nb{index:D4}Pass!{passwordLength}"
        )).ToArray();
}

static async Task SeedUsersAsync(HttpClient httpClient, string connectionString, IReadOnlyList<SeedUser> users)
{
    foreach (var user in users)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/users/register")
        {
            Content = JsonContent.Create(new
            {
                user.Email,
                user.Name,
                user.Password
            })
        };

        using var response = await httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode && response.StatusCode != System.Net.HttpStatusCode.Conflict)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"User seed failed for '{user.Email}': {(int)response.StatusCode} {body}");
        }
    }

    await using var connection = new MySqlConnection(connectionString);
    await connection.OpenAsync();

    foreach (var user in users)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "UPDATE `AspNetUsers` SET `EmailConfirmed` = TRUE WHERE `Email` = @email";
        command.Parameters.AddWithValue("email", user.Email);
        await command.ExecuteNonQueryAsync();
    }
}

static async Task<Guid> GetFirstCategoryIdAsync(HttpClient httpClient)
{
    using var response = await httpClient.GetAsync("/api/categories");
    response.EnsureSuccessStatusCode();

    using var stream = await response.Content.ReadAsStreamAsync();
    using var json = await JsonDocument.ParseAsync(stream);

    if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength() == 0)
    {
        throw new InvalidOperationException("No categories returned by /api/categories.");
    }

    return json.RootElement[0].GetProperty("id").GetGuid();
}

static async Task<Guid> GetFirstIngredientIdAsync(HttpClient httpClient)
{
    using var response = await httpClient.GetAsync("/api/ingredients?pageIndex=0&pageSize=10");
    response.EnsureSuccessStatusCode();

    using var stream = await response.Content.ReadAsStreamAsync();
    using var json = await JsonDocument.ParseAsync(stream);

    if (json.RootElement.ValueKind != JsonValueKind.Array || json.RootElement.GetArrayLength() == 0)
    {
        throw new InvalidOperationException("No ingredients returned by /api/ingredients.");
    }

    if (TryFindIngredientId(json.RootElement[0], out var ingredientId))
    {
        return ingredientId;
    }

    throw new InvalidOperationException("Cannot resolve ingredient id from /api/ingredients response.");
}

static bool TryFindIngredientId(JsonElement element, out Guid id)
{
    if (element.TryGetProperty("id", out var idElement) && idElement.ValueKind == JsonValueKind.String && idElement.TryGetGuid(out id))
    {
        return true;
    }

    if (element.TryGetProperty("children", out var children) && children.ValueKind == JsonValueKind.Array)
    {
        foreach (var child in children.EnumerateArray())
        {
            if (TryFindIngredientId(child, out id))
            {
                return true;
            }
        }
    }

    id = Guid.Empty;
    return false;
}

static MultipartFormDataContent BuildCreateRecipeContent(Guid categoryId, Guid ingredientId, SeedUser user, LoadTestsOptions options)
{
    var content = new MultipartFormDataContent
    {
        { new StringContent($"NBomber recipe {Guid.NewGuid():N}"), "Name" },
        { new StringContent($"Created by {user.Email}"), "Description" },
        { new StringContent("false"), "IsDraft" },
        { new StringContent("false"), "IsAIGeneratedImage" },
        { new StringContent(options.CookingTimeMinutes.ToString()), "CookingTimeMinutes" },
        { new StringContent(categoryId.ToString()), "CategoryId" },
        { new StringContent("Step 1"), "Steps[0].Name" },
        { new StringContent("Mix and cook"), "Steps[0].Description" },
        { new StringContent(ingredientId.ToString()), "Ingredients[0].Id" },
        { new StringContent(options.IngredientQuantity.ToString()), "Ingredients[0].Quantity" }
    };

    return content;
}

sealed class LoadTestsOptions
{
    public const string SectionName = "LoadTests";

    public string BaseUrl { get; init; } = string.Empty;

    public string ConnectionString { get; init; } = string.Empty;

    public int RequestTimeoutSeconds { get; init; }

    public int SeedUsersCount { get; init; }

    public int PasswordLength { get; init; }

    public int WarmUpSeconds { get; init; }

    public int StepDurationSeconds { get; init; }

    public int LowRate { get; init; }

    public int MediumRate { get; init; }

    public int HighRate { get; init; }

    public int RecipesPageSize { get; init; }

    public int IngredientQuantity { get; init; }

    public int CookingTimeMinutes { get; init; }

    public int PageIndex { get; init; }
}

sealed record SeedUser(string Email, string Name, string Password);
