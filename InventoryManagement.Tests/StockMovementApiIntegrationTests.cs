using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class StockMovementApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public StockMovementApiIntegrationTests(
        CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateAdminClientAsync()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "integration.admin@example.com",
                password = "TestAdmin#12345"
            });

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var token = document.RootElement.GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Admin login returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private async Task<HttpClient> CreateStaffClientAsync()
    {
        var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "Stock",
                lastName = "Tester",
                email = $"stock.staff.{Guid.NewGuid():N}@example.com",
                password = "StaffTest#12345"
            });

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var token = document.RootElement.GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Staff registration returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    private static async Task<int> CreateProductAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/products",
            new
            {
                name = $"Stock Test Product {Guid.NewGuid():N}",
                sku = $"STOCK-{Guid.NewGuid():N}",
                description = "Stock movement integration test",
                unitPrice = 100,
                minimumStockLevel = 5
            });

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("id").GetInt32();
    }

    private static Task<HttpResponseMessage> PostMovementAsync(
        HttpClient client,
        int productId,
        int movementType,
        int quantity,
        bool? adjustmentIncrease = null)
    {
        return client.PostAsJsonAsync(
            "/api/stockmovements",
            new
            {
                productId,
                movementType,
                quantity,
                adjustmentIncrease,
                referenceNumber = "TEST-REF-001",
                notes = "Integration test movement"
            });
    }

    private static async Task<JsonDocument> ReadJsonAsync(
        HttpResponseMessage response)
    {
        return JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AnonymousUser_CannotViewStockMovements()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/stockmovements");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUser_CannotCreateStockMovement()
    {
        using var client = _factory.CreateClient();

        var response = await PostMovementAsync(
            client, 1, 1, 10);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateStockInMovement()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 1, 10);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await ReadJsonAsync(response);
        var movement = document.RootElement;

        Assert.Equal(productId, movement.GetProperty("productId").GetInt32());
        Assert.Equal(10, movement.GetProperty("quantityChange").GetInt32());

        var previous = movement.GetProperty("previousQuantity").GetInt32();
        var current = movement.GetProperty("newQuantity").GetInt32();

        Assert.Equal(previous + 10, current);
    }

    [Fact]
    public async Task Staff_CanCreateStockMovement()
    {
        using var client = await CreateStaffClientAsync();
        var productId = await CreateProductAsyncWithAdminAsync();

        var response = await PostMovementAsync(
            client, productId, 1, 5);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    private async Task<int> CreateProductAsyncWithAdminAsync()
    {
        using var admin = await CreateAdminClientAsync();
        return await CreateProductAsync(admin);
    }

    [Fact]
    public async Task StockOut_DecreasesProductStock()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var stockIn = await PostMovementAsync(
            client, productId, 1, 20);

        Assert.Equal(HttpStatusCode.Created, stockIn.StatusCode);

        var response = await PostMovementAsync(
            client, productId, 2, 7);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await ReadJsonAsync(response);
        var movement = document.RootElement;

        Assert.Equal(-7, movement.GetProperty("quantityChange").GetInt32());

        var previous = movement.GetProperty("previousQuantity").GetInt32();
        var current = movement.GetProperty("newQuantity").GetInt32();

        Assert.Equal(previous - 7, current);
    }

    [Fact]
    public async Task AdjustmentIncrease_IncreasesProductStock()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 3, 8, true);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await ReadJsonAsync(response);
        var movement = document.RootElement;

        Assert.Equal(8, movement.GetProperty("quantityChange").GetInt32());

        var previous = movement.GetProperty("previousQuantity").GetInt32();
        var current = movement.GetProperty("newQuantity").GetInt32();

        Assert.Equal(previous + 8, current);
    }

    [Fact]
    public async Task AdjustmentDecrease_DecreasesProductStock()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var stockIn = await PostMovementAsync(
            client, productId, 1, 20);

        Assert.Equal(HttpStatusCode.Created, stockIn.StatusCode);

        var response = await PostMovementAsync(
            client, productId, 3, 5, false);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = await ReadJsonAsync(response);
        var movement = document.RootElement;

        Assert.Equal(-5, movement.GetProperty("quantityChange").GetInt32());

        var previous = movement.GetProperty("previousQuantity").GetInt32();
        var current = movement.GetProperty("newQuantity").GetInt32();

        Assert.Equal(previous - 5, current);
    }

    [Fact]
    public async Task AdjustmentWithoutDirection_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 3, 5);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidMovementType_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 99, 5);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ZeroQuantity_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 1, 0);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task NegativeQuantity_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var response = await PostMovementAsync(
            client, productId, 1, -5);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task MissingProduct_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var response = await PostMovementAsync(
            client, 999999, 1, 10);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task StockOutBeyondAvailableQuantity_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var stockIn = await PostMovementAsync(
            client, productId, 1, 5);

        Assert.Equal(HttpStatusCode.Created, stockIn.StatusCode);

        var response = await PostMovementAsync(
            client, productId, 2, 1000000);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains(
            "Insufficient stock",
            body,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Admin_CanGetStockMovementsByProduct()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var createResponse = await PostMovementAsync(
            client, productId, 1, 12);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var response = await client.GetAsync(
            $"/api/stockmovements/product/{productId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);

        Assert.Contains(
            document.RootElement.GetProperty("items").EnumerateArray(),
            movement => movement.GetProperty("productId").GetInt32() == productId);
    }

    [Fact]
    public async Task Admin_CanGetAllStockMovements()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var createResponse = await PostMovementAsync(
            client, productId, 1, 15);

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var response = await client.GetAsync("/api/stockmovements");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);

        Assert.Contains(
            document.RootElement.GetProperty("items").EnumerateArray(),
            movement => movement.GetProperty("productId").GetInt32() == productId);
    }

    [Fact]
    public async Task StockMovementsByProduct_ReturnsCorrectPaginationMetadata()
    {
        using var client = await CreateAdminClientAsync();
        var productId = await CreateProductAsync(client);

        var firstMovement = await PostMovementAsync(client, productId, 1, 10);
        var secondMovement = await PostMovementAsync(client, productId, 1, 5);

        Assert.Equal(HttpStatusCode.Created, firstMovement.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondMovement.StatusCode);

        var pageOneResponse = await client.GetAsync(
            $"/api/stockmovements/product/{productId}?page=1&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, pageOneResponse.StatusCode);

        using var pageOne = await ReadJsonAsync(pageOneResponse);
        var firstPage = pageOne.RootElement;

        Assert.Single(firstPage.GetProperty("items").EnumerateArray());
        Assert.Equal(1, firstPage.GetProperty("page").GetInt32());
        Assert.Equal(1, firstPage.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, firstPage.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, firstPage.GetProperty("totalPages").GetInt32());
        Assert.False(firstPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.True(firstPage.GetProperty("hasNextPage").GetBoolean());

        var pageTwoResponse = await client.GetAsync(
            $"/api/stockmovements/product/{productId}?page=2&pageSize=1");

        Assert.Equal(HttpStatusCode.OK, pageTwoResponse.StatusCode);

        using var pageTwo = await ReadJsonAsync(pageTwoResponse);
        var secondPage = pageTwo.RootElement;

        Assert.Single(secondPage.GetProperty("items").EnumerateArray());
        Assert.Equal(2, secondPage.GetProperty("page").GetInt32());
        Assert.True(secondPage.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(secondPage.GetProperty("hasNextPage").GetBoolean());
    }

    [Fact]
    public async Task GetAllStockMovements_ClampsPageSizeToMaximum()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/stockmovements?page=1&pageSize=500");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);

        Assert.Equal(
            100,
            document.RootElement.GetProperty("pageSize").GetInt32());

        Assert.True(
            document.RootElement.GetProperty("items").GetArrayLength() <= 100);
    }

    [Fact]
    public async Task GetAllStockMovements_NormalisesInvalidPageNumber()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/stockmovements?page=0&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);

        Assert.Equal(
            1,
            document.RootElement.GetProperty("page").GetInt32());
    }

    [Fact]
    public async Task InvalidProductId_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/stockmovements/product/0");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UndefinedMovementType_ReturnsBadRequest()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/stockmovements",
            new
            {
                productId = 1,
                movementType = 999,
                quantity = 5
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
