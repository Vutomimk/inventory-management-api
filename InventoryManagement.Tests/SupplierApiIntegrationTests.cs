using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class SupplierApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public SupplierApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateStaffClientAsync()
    {
        var client = _factory.CreateClient();
        var email = $"supplier.staff.{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "Supplier",
                lastName = "Tester",
                email,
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

    private static object SupplierRequest(string companyName)
    {
        return new
        {
            companyName,
            contactName = "John Supplier",
            email = "contact@example.com",
            phone = "0123456789",
            address = "Johannesburg, South Africa"
        };
    }

    [Fact]
    public async Task AnonymousUser_CannotViewSuppliers()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CanViewSuppliers()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCreateSupplier()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/suppliers",
            SupplierRequest($"Restricted Supplier {Guid.NewGuid():N}"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotDeactivateSupplier()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PatchAsync(
            "/api/suppliers/1/deactivate",
            null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateSupplier()
    {
        using var client = await CreateAdminClientAsync();

        var companyName = $"Integration Supplier {Guid.NewGuid():N}";

        var response = await client.PostAsJsonAsync(
            "/api/suppliers",
            SupplierRequest(companyName));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var supplier = document.RootElement;

        Assert.True(supplier.GetProperty("id").GetInt32() > 0);
        Assert.Equal(companyName, supplier.GetProperty("companyName").GetString());
        Assert.Equal("John Supplier", supplier.GetProperty("contactName").GetString());
        Assert.Equal("contact@example.com", supplier.GetProperty("email").GetString());
        Assert.Equal("0123456789", supplier.GetProperty("phone").GetString());
        Assert.Equal("Johannesburg, South Africa", supplier.GetProperty("address").GetString());
        Assert.True(supplier.GetProperty("isActive").GetBoolean());
        Assert.Equal(0, supplier.GetProperty("productCount").GetInt32());
    }

    [Fact]
    public async Task Admin_CanFindCreatedSupplierInSupplierList()
    {
        using var client = await CreateAdminClientAsync();

        var companyName = $"Listed Supplier {Guid.NewGuid():N}";

        var createResponse = await client.PostAsJsonAsync(
            "/api/suppliers",
            SupplierRequest(companyName));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var listResponse = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await listResponse.Content.ReadAsStringAsync());

        var suppliers = document.RootElement.EnumerateArray();

        Assert.Contains(
            suppliers,
            supplier => supplier.GetProperty("companyName").GetString() == companyName);
    }

    [Fact]
    public async Task Admin_CanDeactivateSupplier()
    {
        using var client = await CreateAdminClientAsync();

        var companyName = $"Deactivate Supplier {Guid.NewGuid():N}";

        var createResponse = await client.PostAsJsonAsync(
            "/api/suppliers",
            SupplierRequest(companyName));

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var createdDocument = JsonDocument.Parse(
            await createResponse.Content.ReadAsStringAsync());

        var supplierId = createdDocument.RootElement
            .GetProperty("id").GetInt32();

        var deactivateResponse = await client.PatchAsync(
            $"/api/suppliers/{supplierId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        var listResponse = await client.GetAsync("/api/suppliers");

        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);

        using var listDocument = JsonDocument.Parse(
            await listResponse.Content.ReadAsStringAsync());

        var supplier = listDocument.RootElement
            .EnumerateArray()
            .Single(item => item.GetProperty("id").GetInt32() == supplierId);

        Assert.False(supplier.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Admin_DeactivateMissingSupplier_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PatchAsync(
            "/api/suppliers/999999/deactivate",
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateSupplierWithTooShortCompanyName()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/suppliers",
            new
            {
                companyName = "A",
                contactName = "Test Contact",
                email = "contact@example.com"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateSupplierWithInvalidEmail()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/suppliers",
            new
            {
                companyName = $"Invalid Email Supplier {Guid.NewGuid():N}",
                contactName = "Test Contact",
                email = "not-an-email"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
