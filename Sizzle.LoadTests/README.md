# Sizzle.LoadTests

NBomber-based load tests for Sizzle API.

## Scenario

Measured scenario per virtual user:

1. Login
2. Create recipe
3. Get recipes

Before measurement, users are seeded:

1. Register users via API
2. Confirm all seeded users directly in DB

## Configuration

Configuration is loaded from:

- `appsettings.json`
- `appsettings.Development.json` (when `DOTNET_ENVIRONMENT=Development` or `ASPNETCORE_ENVIRONMENT=Development`)

Load test options are in the `LoadTests` section, including:

- `BaseUrl`
- `ConnectionString`
- `RequestTimeoutSeconds`
- `SeedUsersCount`
- `WarmUpSeconds`
- `StepDurationSeconds`
- `LowRate`
- `MediumRate`
- `HighRate`

## Run

```bash
dotnet run --project Sizzle.LoadTests/Sizzle.LoadTests.csproj
```
