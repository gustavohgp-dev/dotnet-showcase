using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DotNetGameInventoryAPI.Data;
using DotNetGameInventoryAPI.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GameInventoryApi.Tests;

[Collection(ApiCollectionFixture.Name)]
public sealed class InventoryApiTests : IAsyncLifetime
{
    private readonly PostgreSqlApiFixture _fixture;
    private readonly HttpClient _client;

    public InventoryApiTests(PostgreSqlApiFixture fixture)
    {
        _fixture = fixture;
        _client = fixture.Factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        using IServiceScope scope = _fixture.Factory.Services.CreateScope();
        AppDbContext context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await context.Database.EnsureDeletedAsync();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetInventory_ReturnsOk()
    {
        HttpResponseMessage response = await _client.GetAsync("/Inventory");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateAndReadItem_ReturnsCreatedItem()
    {
        await AuthenticateAsync();

        HttpResponseMessage createResponse = await _client.PostAsJsonAsync(
            "/Inventory",
            new CreateInventoryItemDto { Name = "Integration Potion", Quantity = 3 });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        InventoryItem created =
            await createResponse.Content.ReadFromJsonAsync<InventoryItem>()
            ?? throw new InvalidOperationException("Created item response was empty.");

        HttpResponseMessage getResponse = await _client.GetAsync($"/Inventory/{created.Id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        InventoryItem? stored =
            await getResponse.Content.ReadFromJsonAsync<InventoryItem>();

        Assert.NotNull(stored);
        Assert.Equal("Integration Potion", stored.Name);
        Assert.Equal(3, stored.Quantity);
    }

    [Fact]
    public async Task GetMissingItem_ReturnsNotFound()
    {
        HttpResponseMessage response = await _client.GetAsync("/Inventory/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CreateWithoutLogin_ReturnsUnauthorized()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/Inventory",
            new CreateInventoryItemDto { Name = "Unauthorized Item", Quantity = 1 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task AuthenticateAsync()
    {
        HttpResponseMessage loginResponse = await _client.PostAsJsonAsync(
            "/Auth/login",
            new LoginDto { Username = "admin", Password = "123" });

        Assert.Equal(HttpStatusCode.OK, loginResponse.StatusCode);

        LoginResult login =
            await loginResponse.Content.ReadFromJsonAsync<LoginResult>()
            ?? throw new InvalidOperationException("Login response was empty.");

        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", login.Token);
    }

    private sealed record LoginResult(string Token);
}
