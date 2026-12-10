using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public static class TestAuthHelper
{
    public static async Task<HttpClient> CreateStaffClientAsync(
        CustomWebApplicationFactory factory,
        string firstName = "Test",
        string lastName = "User")
    {
        var client = factory.CreateClient();

        var adminLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "integration.admin@example.com",
                password = "TestAdmin#12345"
            });

        adminLogin.EnsureSuccessStatusCode();

        using var adminDocument = JsonDocument.Parse(
            await adminLogin.Content.ReadAsStringAsync());

        var adminToken = adminDocument.RootElement
            .GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(adminToken))
            throw new InvalidOperationException("Admin login returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", adminToken);

        var email = $"staff.{Guid.NewGuid():N}@example.com";
        const string password = "StaffTest#12345";

        var createResponse = await client.PostAsJsonAsync(
            "/api/users",
            new
            {
                firstName,
                lastName,
                email,
                password,
                role = "Staff"
            });

        createResponse.EnsureSuccessStatusCode();

        client.DefaultRequestHeaders.Authorization = null;

        var staffLogin = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { email, password });

        staffLogin.EnsureSuccessStatusCode();

        using var staffDocument = JsonDocument.Parse(
            await staffLogin.Content.ReadAsStringAsync());

        var staffToken = staffDocument.RootElement
            .GetProperty("token").GetString();

        if (string.IsNullOrWhiteSpace(staffToken))
            throw new InvalidOperationException("Staff login returned no token.");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", staffToken);

        return client;
    }
}
