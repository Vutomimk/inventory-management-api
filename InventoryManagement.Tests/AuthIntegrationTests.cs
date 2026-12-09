using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static object RegistrationRequest(string email)
    {
        return new
        {
            firstName = "Test",
            lastName = "User",
            email,
            password = "StaffTest#12345"
        };
    }

    private async Task<string> RegisterAndGetTokenAsync()
    {
        var email = $"staff.{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        return document.RootElement.GetProperty("token").GetString()
            ?? throw new InvalidOperationException("Registration returned no token.");
    }

    [Fact]
    public async Task AnonymousUser_CannotViewProducts()
    {
        var response = await _client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registration_CreatesStaffAccountAndReturnsToken()
    {
        var email = $"staff.{Guid.NewGuid():N}@example.com";

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;

        Assert.False(string.IsNullOrWhiteSpace(
            root.GetProperty("token").GetString()));

        var roles = root.GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString());

        Assert.Contains("Staff", roles);
    }

    [Fact]
    public async Task Registration_WithExistingEmail_ReturnsConflict()
    {
        var email = $"duplicate.{Guid.NewGuid():N}@example.com";

        var firstResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        var secondResponse = await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task RegisteredUser_CanLogin()
    {
        var email = $"login.{Guid.NewGuid():N}@example.com";

        await _client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        var response = await _client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email,
                password = "StaffTest#12345"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        Assert.False(string.IsNullOrWhiteSpace(
            document.RootElement.GetProperty("token").GetString()));
    }

    [Fact]
    public async Task Staff_CannotCreateProducts()
    {
        var token = await RegisterAndGetTokenAsync();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.PostAsJsonAsync(
            "/api/products",
            new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotDeleteProducts()
    {
        var token = await RegisterAndGetTokenAsync();

        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.DeleteAsync("/api/products/999999");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
