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

    [Fact]
    public async Task CreateWithInvalidInput_ReturnsBadRequest()
    {
        await AuthenticateAsync();

        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/Inventory",
            new CreateInventoryItemDto { Name = string.Empty, Quantity = 1000 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateWithInvalidInput_ReturnsBadRequest()
    {
        await AuthenticateAsync();
        InventoryItem item = await CreateItemAsync();

        HttpResponseMessage response = await _client.PutAsJsonAsync(
            $"/Inventory/{item.Id}",
            new UpdateInventoryItemDto { Name = string.Empty, Quantity = 1000 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UpdateMissingItem_ReturnsNotFound()
    {
        await AuthenticateAsync();

        HttpResponseMessage response = await _client.PutAsJsonAsync(
            "/Inventory/2147483647",
            new UpdateInventoryItemDto { Name = "Missing Item", Quantity = 1 });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateItem_ReturnsUpdatedItem()
    {
        await AuthenticateAsync();
        InventoryItem item = await CreateItemAsync();

        HttpResponseMessage response = await _client.PutAsJsonAsync(
            $"/Inventory/{item.Id}",
            new UpdateInventoryItemDto { Name = "Updated Potion", Quantity = 5 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        InventoryItem? updated =
            await response.Content.ReadFromJsonAsync<InventoryItem>();

        Assert.NotNull(updated);
        Assert.Equal(item.Id, updated.Id);
        Assert.Equal("Updated Potion", updated.Name);
        Assert.Equal(5, updated.Quantity);
    }

    [Fact]
    public async Task DeleteMissingItem_ReturnsNotFound()
    {
        await AuthenticateAsync();

        HttpResponseMessage response = await _client.DeleteAsync("/Inventory/2147483647");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteItem_ReturnsNoContentAndRemovesItem()
    {
        await AuthenticateAsync();
        InventoryItem item = await CreateItemAsync();

        HttpResponseMessage deleteResponse = await _client.DeleteAsync($"/Inventory/{item.Id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        HttpResponseMessage getResponse = await _client.GetAsync($"/Inventory/{item.Id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    private async Task<InventoryItem> CreateItemAsync()
    {
        HttpResponseMessage response = await _client.PostAsJsonAsync(
            "/Inventory",
            new CreateInventoryItemDto { Name = "Integration Potion", Quantity = 3 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return await response.Content.ReadFromJsonAsync<InventoryItem>()
            ?? throw new InvalidOperationException("Created item response was empty.");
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
