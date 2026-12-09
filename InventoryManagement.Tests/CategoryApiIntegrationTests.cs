using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class CategoryApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public CategoryApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<HttpClient> CreateStaffClientAsync()
    {
        var client = _factory.CreateClient();

        var email = $"category.staff.{Guid.NewGuid():N}@example.com";

        var registerResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "Category",
                lastName = "Tester",
                email,
                password = "StaffTest#12345"
            });

        registerResponse.EnsureSuccessStatusCode();

        using var document = JsonDocument.Parse(
            await registerResponse.Content.ReadAsStringAsync());

        var token = document.RootElement
            .GetProperty("token")
            .GetString();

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

        var token = document.RootElement
            .GetProperty("token")
            .GetString();

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Admin login returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }

    [Fact]
    public async Task AnonymousUser_CannotViewCategories()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CanViewCategories()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.GetAsync("/api/categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCreateCategory()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name = $"Staff Category {Guid.NewGuid():N}",
                description = "Should not be created."
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotUpdateCategory()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PutAsJsonAsync(
            "/api/categories/1",
            new
            {
                name = "Updated by Staff",
                description = "Should not be updated."
            });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotDeactivateCategory()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PatchAsync(
            "/api/categories/1/deactivate",
            null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanCreateUpdateAndDeactivateCategory()
    {
        using var client = await CreateAdminClientAsync();

        var originalName = $"Integration Category {Guid.NewGuid():N}";
        var updatedName = $"Updated Category {Guid.NewGuid():N}";

        var createResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name = originalName,
                description = "Created through an API integration test."
            });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var createdDocument = JsonDocument.Parse(
            await createResponse.Content.ReadAsStringAsync());

        var created = createdDocument.RootElement;
        var categoryId = created.GetProperty("id").GetInt32();

        Assert.Equal(originalName, created.GetProperty("name").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());

        var getResponse = await client.GetAsync(
            $"/api/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var getDocument = JsonDocument.Parse(
            await getResponse.Content.ReadAsStringAsync());

        Assert.Equal(
            originalName,
            getDocument.RootElement.GetProperty("name").GetString());

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/categories/{categoryId}",
            new
            {
                name = updatedName,
                description = "Updated through an API integration test."
            });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using var updateDocument = JsonDocument.Parse(
            await updateResponse.Content.ReadAsStringAsync());

        Assert.Equal(
            updatedName,
            updateDocument.RootElement.GetProperty("name").GetString());

        var deactivateResponse = await client.PatchAsync(
            $"/api/categories/{categoryId}/deactivate",
            null);

        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        var finalGetResponse = await client.GetAsync(
            $"/api/categories/{categoryId}");

        Assert.Equal(HttpStatusCode.OK, finalGetResponse.StatusCode);

        using var finalDocument = JsonDocument.Parse(
            await finalGetResponse.Content.ReadAsStringAsync());

        Assert.False(
            finalDocument.RootElement.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Admin_CannotCreateCategoryWithDuplicateName()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"Duplicate Category {Guid.NewGuid():N}";

        var firstResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name,
                description = "First category."
            });

        var secondResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name,
                description = "Duplicate category."
            });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotUpdateCategoryWithDuplicateName()
    {
        using var client = await CreateAdminClientAsync();

        var firstName = $"First Category {Guid.NewGuid():N}";
        var secondName = $"Second Category {Guid.NewGuid():N}";

        var firstResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new { name = firstName });

        var secondResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new { name = secondName });

        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondResponse.StatusCode);

        using var firstDocument = JsonDocument.Parse(
            await firstResponse.Content.ReadAsStringAsync());

        var firstId = firstDocument.RootElement
            .GetProperty("id").GetInt32();

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/categories/{firstId}",
            new
            {
                name = secondName,
                description = "Duplicate update."
            });

        Assert.Equal(HttpStatusCode.Conflict, updateResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_CanKeepTheSameCategoryNameWhenUpdating()
    {
        using var client = await CreateAdminClientAsync();

        var name = $"Unchanged Category {Guid.NewGuid():N}";

        var createResponse = await client.PostAsJsonAsync(
            "/api/categories",
            new { name });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        using var document = JsonDocument.Parse(
            await createResponse.Content.ReadAsStringAsync());

        var categoryId = document.RootElement
            .GetProperty("id").GetInt32();

        var updateResponse = await client.PutAsJsonAsync(
            $"/api/categories/{categoryId}",
            new
            {
                name,
                description = "Description updated without changing the name."
            });

        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
    }

    [Fact]
    public async Task Admin_GetMissingCategory_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            "/api/categories/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_UpdateMissingCategory_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PutAsJsonAsync(
            "/api/categories/999999",
            new
            {
                name = "Missing Category",
                description = "This category does not exist."
            });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_DeactivateMissingCategory_ReturnsNotFound()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PatchAsync(
            "/api/categories/999999/deactivate",
            null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CannotCreateCategoryWithInvalidName()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/categories",
            new
            {
                name = "A",
                description = "Invalid short name."
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
