using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class ProductApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public ProductApiIntegrationTests(CustomWebApplicationFactory factory)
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
                firstName = "Product",
                lastName = "Tester",
                email = $"product.staff.{Guid.NewGuid():N}@example.com",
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

    private static object ProductRequest(
        string name,
        string? sku = null,
        decimal price = 100,
        int minimumStock = 5,
        int? categoryId = null,
        int? supplierId = null)
    {
        return new
        {
            name,
            sku = sku ?? $"SKU-{Guid.NewGuid():N}",
            description = "Integration test product",
            unitPrice = price,
            minimumStockLevel = minimumStock,
            categoryId,
            supplierId
        };
    }

    private static async Task<int> CreateProductAsync(
        HttpClient client,
        string name,
        string? sku = null,
        decimal price = 100,
        int minimumStock = 5)
    {
        var response = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest(name, sku, price, minimumStock));

        response.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task AnonymousUser_CannotViewProducts()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CanViewProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCreateProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest("Restricted Product"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotUpdateProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PutAsJsonAsync(
            "/api/products/1",
            ProductRequest("Restricted Update"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotDeleteProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.DeleteAsync("/api/products/1");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateProduct()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"Integration Product {Guid.NewGuid():N}";
        var sku = $"SKU-{Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest(name, sku, 250, 10));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var product = document.RootElement;

        Assert.True(product.GetProperty("id").GetInt32() > 0);
        Assert.Equal(name, product.GetProperty("name").GetString());
        Assert.Equal(sku, product.GetProperty("sku").GetString());
        Assert.Equal(250, product.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(0, product.GetProperty("quantityInStock").GetInt32());
        Assert.Equal(10, product.GetProperty("minimumStockLevel").GetInt32());
        Assert.True(product.GetProperty("isOutOfStock").GetBoolean());
    }

    [Fact]
    public async Task Admin_CanGetProductById()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"Get Product {Guid.NewGuid():N}";
        var id = await CreateProductAsync(client, name);

        var response = await client.GetAsync($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Equal(
            name,
            document.RootElement.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Admin_GetMissingProduct_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync("/api/products/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanUpdateProduct()
    {
        using var client = await CreateAdminClientAsync();

        var id = await CreateProductAsync(
            client,
            $"Original Product {Guid.NewGuid():N}");

        var updatedName = $"Updated Product {Guid.NewGuid():N}";
        var updatedSku = $"UPDATED-{Guid.NewGuid():N}";

        var response = await client.PutAsJsonAsync(
            $"/api/products/{id}",
            ProductRequest(updatedName, updatedSku, 350, 15));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var getResponse = await client.GetAsync($"/api/products/{id}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await getResponse.Content.ReadAsStringAsync());

        var product = document.RootElement;

        Assert.Equal(updatedName, product.GetProperty("name").GetString());
        Assert.Equal(updatedSku, product.GetProperty("sku").GetString());
        Assert.Equal(350, product.GetProperty("unitPrice").GetDecimal());
        Assert.Equal(15, product.GetProperty("minimumStockLevel").GetInt32());
    }

    [Fact]
    public async Task Admin_UpdateMissingProduct_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync(
            "/api/products/999999",
            ProductRequest("Missing Product"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateProductWithDuplicateSku()
    {
        using var client = await CreateAdminClientAsync();

        var sku = $"DUPLICATE-{Guid.NewGuid():N}";

        var firstResponse = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest("First Product", sku));

        var secondResponse = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest("Second Product", sku));

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotUpdateProductWithAnotherProductsSku()
    {
        using var client = await CreateAdminClientAsync();

        var existingSku = $"EXISTING-{Guid.NewGuid():N}";

        await CreateProductAsync(
            client,
            $"First Product {Guid.NewGuid():N}",
            existingSku);

        var secondId = await CreateProductAsync(
            client,
            $"Second Product {Guid.NewGuid():N}");

        var response = await client.PutAsJsonAsync(
            $"/api/products/{secondId}",
            ProductRequest("Updated Product", existingSku));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateProductWithInvalidPrice()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/products",
            ProductRequest("Invalid Price Product", price: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateProductWithInvalidCategory()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/products",
            new
            {
                name = "Invalid Category Product",
                sku = $"INVALID-CAT-{Guid.NewGuid():N}",
                unitPrice = 100,
                minimumStockLevel = 5,
                categoryId = 999999
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanDeleteProduct()
    {
        using var client = await CreateAdminClientAsync();

        var id = await CreateProductAsync(
            client,
            $"Delete Product {Guid.NewGuid():N}");

        var deleteResponse = await client.DeleteAsync(
            $"/api/products/{id}");

        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await client.GetAsync(
            $"/api/products/{id}");

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_DeleteMissingProduct_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.DeleteAsync("/api/products/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanSearchProducts()
    {
        using var client = await CreateAdminClientAsync();

        var uniqueName = $"Searchable-{Guid.NewGuid():N}";

        await CreateProductAsync(client, uniqueName);

        var response = await client.GetAsync(
            $"/api/products?search={Uri.EscapeDataString(uniqueName)}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var items = document.RootElement.GetProperty("items");

        Assert.Contains(
            items.EnumerateArray(),
            item => item.GetProperty("name").GetString() == uniqueName);

        Assert.Equal(1, document.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Admin_CanFilterProductsByPrice()
    {
        using var client = await CreateAdminClientAsync();

        var prefix = $"PriceFilter-{Guid.NewGuid():N}";

        await CreateProductAsync(client, $"{prefix}-Low", price: 50);
        await CreateProductAsync(client, $"{prefix}-Middle", price: 100);
        await CreateProductAsync(client, $"{prefix}-High", price: 200);

        var response = await client.GetAsync(
            $"/api/products?search={Uri.EscapeDataString(prefix)}&minPrice=75&maxPrice=150");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var items = document.RootElement.GetProperty("items");

        Assert.Single(items.EnumerateArray());

        Assert.Equal(
            100,
            items[0].GetProperty("unitPrice").GetDecimal());
    }

    [Fact]
    public async Task Admin_CanSortProductsByPriceDescending()
    {
        using var client = await CreateAdminClientAsync();

        var prefix = $"SortPrice-{Guid.NewGuid():N}";

        await CreateProductAsync(client, $"{prefix}-Low", price: 50);
        await CreateProductAsync(client, $"{prefix}-High", price: 200);
        await CreateProductAsync(client, $"{prefix}-Middle", price: 100);

        var response = await client.GetAsync(
            $"/api/products?search={Uri.EscapeDataString(prefix)}&sortBy=price&sortDescending=true");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var prices = document.RootElement.GetProperty("items")
            .EnumerateArray()
            .Select(item => item.GetProperty("unitPrice").GetDecimal())
            .ToList();

        Assert.Equal(new decimal[] { 200, 100, 50 }, prices);
    }

    [Fact]
    public async Task Admin_CanRetrievePagedProducts()
    {
        using var client = await CreateAdminClientAsync();

        var prefix = $"Pagination-{Guid.NewGuid():N}";

        for (var i = 1; i <= 3; i++)
        {
            await CreateProductAsync(
                client,
                $"{prefix}-{i}");
        }

        var response = await client.GetAsync(
            $"/api/products?search={Uri.EscapeDataString(prefix)}&page=1&pageSize=2");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var result = document.RootElement;

        Assert.Equal(1, result.GetProperty("page").GetInt32());
        Assert.Equal(2, result.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, result.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, result.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task Admin_CannotUseInvalidSortField()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/products?sortBy=invalidField");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotUseInvalidPriceRange()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/products?minPrice=500&maxPrice=100");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanRetrieveOutOfStockProducts()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"OutOfStock-{Guid.NewGuid():N}";

        await CreateProductAsync(client, name);

        var response = await client.GetAsync("/api/products/out-of-stock");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.Contains(
            document.RootElement.EnumerateArray(),
            item => item.GetProperty("name").GetString() == name);
    }

    [Fact]
    public async Task Admin_CanRetrieveLowStockProducts()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync("/api/products/low-stock");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.IsType<JsonElement>(document.RootElement);
        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
    }

    [Fact]
    public async Task Admin_CanExportProductsToCsv()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"CSVProduct-{Guid.NewGuid():N}";

        await CreateProductAsync(client, name);

        var response = await client.GetAsync("/api/products/export/csv");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        Assert.Contains(
            "text/csv",
            response.Content.Headers.ContentType?.MediaType ?? "");

        Assert.NotNull(response.Content.Headers.ContentDisposition);

        var csv = await response.Content.ReadAsStringAsync();

        Assert.Contains("Name", csv);
        Assert.Contains("SKU", csv);
        Assert.Contains(name, csv);
    }

    [Fact]
    public async Task Admin_CannotExportWithInvalidFilters()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/products/export/csv?minPrice=500&maxPrice=100");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidCategoryId_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var request = ProductRequest(
            "Invalid Category Product",
            categoryId: 0);

        var response = await client.PostAsJsonAsync(
            "/api/products",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidSupplierId_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var request = ProductRequest(
            "Invalid Supplier Product",
            supplierId: -1);

        var response = await client.PostAsJsonAsync(
            "/api/products",
            request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}

