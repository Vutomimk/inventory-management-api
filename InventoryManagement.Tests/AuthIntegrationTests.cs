using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace InventoryManagement.Tests;

public class AuthIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private const string JwtKey =
        "InventoryIntegrationTestSigningKey2026-StrongEnough";

    private const string JwtIssuer = "InventoryIntegrationTests";

    private const string JwtAudience = "InventoryIntegrationTestClient";

    private readonly CustomWebApplicationFactory _factory;

    public AuthIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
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
            .GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(token))
            throw new InvalidOperationException("Admin login returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return client;
    }
    private Task<HttpClient> CreateStaffClientAsync()
    {
        return TestAuthHelper.CreateStaffClientAsync(
            _factory,
            "Test",
            "User");
    }
    private static string CreateTestToken(
        string? issuer = null,
        string? audience = null,
        string? signingKey = null,
        DateTime? expiresUtc = null)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(signingKey ?? JwtKey));

        var credentials = new SigningCredentials(
            key,
            SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "security-test"),
            new Claim(ClaimTypes.Role, "Staff")
        };

        var token = new JwtSecurityToken(
            issuer: issuer ?? JwtIssuer,
            audience: audience ?? JwtAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-10),
            expires: expiresUtc ?? DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task<HttpResponseMessage> RequestWithTokenAsync(string token)
    {
        using var client = _factory.CreateClient();

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        return await client.GetAsync("/api/products");
    }

    [Fact]
    public async Task AnonymousUser_CannotViewProducts()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Registration_CreatesStaffAccountAndReturnsUserDetails()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"staff.{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var root = document.RootElement;

        Assert.True(root.GetProperty("userId").GetInt32() > 0);
        Assert.Equal(email, root.GetProperty("email").GetString());
        Assert.False(root.TryGetProperty("token", out _));

        var roles = root.GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString());

        Assert.Contains("Staff", roles);
    }

    [Fact]
    public async Task Registration_WithExistingEmail_ReturnsConflict()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"duplicate.{Guid.NewGuid():N}@example.com";

        var firstResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        var secondResponse = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        Assert.Equal(HttpStatusCode.OK, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Registration_CannotAssignAdminRole()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"roletest.{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "Role",
                lastName = "Tester",
                email,
                password = "StaffTest#12345",
                role = "Admin"
            });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());

        var roles = document.RootElement
            .GetProperty("roles")
            .EnumerateArray()
            .Select(role => role.GetString())
            .ToList();

        Assert.Contains("Staff", roles);
        Assert.DoesNotContain("Admin", roles);
    }

    [Fact]
    public async Task Registration_WithInvalidEmail_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest("invalid-email"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Registration_WithShortPassword_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                firstName = "Test",
                lastName = "User",
                email = $"short.{Guid.NewGuid():N}@example.com",
                password = "123"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Registration_WithMissingRequiredFields_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/auth/register",
            new
            {
                email = $"missing.{Guid.NewGuid():N}@example.com",
                password = "StaffTest#12345"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RegisteredUser_CanLogin()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"login.{Guid.NewGuid():N}@example.com";

        var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        registration.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Authorization = null;

        var response = await client.PostAsJsonAsync(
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
    public async Task Login_WithIncorrectPassword_ReturnsUnauthorized()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"wrongpass.{Guid.NewGuid():N}@example.com";

        var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        registration.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Authorization = null;

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email,
                password = "WrongPassword#123"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_AfterFiveFailedAttempts_IsLockedOut()
    {
        using var client = await CreateAdminClientAsync();

        var email = $"lockout.{Guid.NewGuid():N}@example.com";

        var registration = await client.PostAsJsonAsync(
            "/api/auth/register",
            RegistrationRequest(email));

        registration.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Authorization = null;

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            var failedLogin = await client.PostAsJsonAsync(
                "/api/auth/login",
                new
                {
                    email,
                    password = "WrongPassword#123"
                });

            Assert.Equal(
                HttpStatusCode.Unauthorized,
                failedLogin.StatusCode);
        }

        var correctPasswordLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email,
                password = "StaffTest#12345"
            });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            correctPasswordLogin.StatusCode);
    }
    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsUnauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = $"unknown.{Guid.NewGuid():N}@example.com",
                password = "StaffTest#12345"
            });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotCreateProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.PostAsJsonAsync(
            "/api/products",
            new { });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Staff_CannotDeleteProducts()
    {
        using var client = await CreateStaffClientAsync();

        var response = await client.DeleteAsync("/api/products/999999");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Jwt_WithMalformedToken_ReturnsUnauthorized()
    {
        using var response = await RequestWithTokenAsync("not.a.valid.jwt");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Jwt_WithInvalidSignature_ReturnsUnauthorized()
    {
        var token = CreateTestToken(
            signingKey: "AnIncorrectSigningKeyForSecurityTests2026");

        using var response = await RequestWithTokenAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Jwt_WithIncorrectIssuer_ReturnsUnauthorized()
    {
        var token = CreateTestToken(
            issuer: "IncorrectIssuer");

        using var response = await RequestWithTokenAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Jwt_WithIncorrectAudience_ReturnsUnauthorized()
    {
        var token = CreateTestToken(
            audience: "IncorrectAudience");

        using var response = await RequestWithTokenAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Jwt_WithExpiredToken_ReturnsUnauthorized()
    {
        var token = CreateTestToken(
            expiresUtc: DateTime.UtcNow.AddMinutes(-5));

        using var response = await RequestWithTokenAsync(token);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}



