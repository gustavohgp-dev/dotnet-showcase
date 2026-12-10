using DotNetGameInventoryAPI.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;

namespace GameInventoryApi.Tests;

public class PostgreSqlApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container =
        new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("inventory_test")
        .WithUsername("testuser")
        .WithPassword("inventory_test")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        string containerConnectionString = _container.GetConnectionString();

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureAppConfiguration((_, configuration) =>
                {
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:InventoryDb"] = containerConnectionString,
                        ["Jwt:SecretKey"] = "test-only-secret-key-that-is-at-least-32-characters",
                        ["Jwt:Issuer"] = "GameInventoryApi.Tests",
                        ["Jwt:Audience"] = "GameInventoryApi.Tests",
                        ["Jwt:ExpiryMinutes"] = "30"
                    });
                });

                builder.ConfigureTestServices(services =>
                {
                    services.RemoveAll<AppDbContext>();
                    services.AddScoped<AppDbContext>(_ =>
                        new AppDbContext(
                            new DbContextOptionsBuilder<AppDbContext>()
                                .UseNpgsql(containerConnectionString)
                                .Options));
                });
            });

        using IServiceScope scope = Factory.Services.CreateScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!string.Equals(
                context.Database.GetConnectionString(),
                containerConnectionString,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The integration-test AppDbContext is not using its Testcontainers connection.");
        }

        await context.Database.MigrateAsync();
    }
    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _container.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollectionFixture : ICollectionFixture<PostgreSqlApiFixture>
{
    public const string Name = "PostgreSQL API";
}
