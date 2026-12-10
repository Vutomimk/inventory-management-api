using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Application.DTOs.Dashboard;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace InventoryManagement.Tests;

public class DashboardApiIntegrationTests
    : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public DashboardApiIntegrationTests(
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

    private static async Task<int> CreateProductAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/products",
            new
            {
                name = $"Dashboard Product {Guid.NewGuid():N}",
                sku = $"DASH-{Guid.NewGuid():N}",
                description = "Dashboard integration test product",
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
                referenceNumber = $"DASH-{Guid.NewGuid():N}",
                notes = "Dashboard reporting integration test"
            });
    }

    private static async Task<JsonDocument> ReadJsonAsync(
        HttpResponseMessage response)
    {
        return JsonDocument.Parse(
            await response.Content.ReadAsStringAsync());
    }

    private static async Task<JsonDocument> GetMovementReportAsync(
        HttpClient client,
        string query = "")
    {
        var response = await client.GetAsync(
            $"/api/dashboard/stock-movements{query}");

        response.EnsureSuccessStatusCode();

        return await ReadJsonAsync(response);
    }

    [Fact]
    public async Task AnonymousUser_CannotAccessDashboardSummary()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUser_CannotAccessCategoryReport()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/dashboard/categories");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AnonymousUser_CannotAccessStockMovementReport()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync(
            "/api/dashboard/stock-movements");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CanGetDashboardSummary()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);
        var summary = document.RootElement;

        Assert.True(summary.GetProperty("totalProducts").GetInt32() >= 0);
        Assert.True(summary.GetProperty("totalStockUnits").GetInt32() >= 0);
        Assert.True(summary.GetProperty("totalInventoryValue").GetDecimal() >= 0);
        Assert.True(summary.GetProperty("lowStockProducts").GetInt32() >= 0);
        Assert.True(summary.GetProperty("outOfStockProducts").GetInt32() >= 0);
    }

    [Fact]
    public async Task Admin_CanGetCategoryInventoryReport()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync("/api/dashboard/categories");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonAsync(response);

        Assert.Equal(JsonValueKind.Array, document.RootElement.ValueKind);
    }

    [Fact]
    public async Task StockMovementReport_ReturnsCorrectMovementTotals()
    {
        using var client = await CreateAdminClientAsync();

        using var before = await GetMovementReportAsync(client);
        var previous = before.RootElement;

        var productId = await CreateProductAsync(client);

        var stockIn = await PostMovementAsync(
            client, productId, 1, 10);

        Assert.Equal(HttpStatusCode.Created, stockIn.StatusCode);

        var stockOut = await PostMovementAsync(
            client, productId, 2, 3);

        Assert.Equal(HttpStatusCode.Created, stockOut.StatusCode);

        var adjustmentIncrease = await PostMovementAsync(
            client, productId, 3, 4, true);

        Assert.Equal(HttpStatusCode.Created, adjustmentIncrease.StatusCode);

        var adjustmentDecrease = await PostMovementAsync(
            client, productId, 3, 2, false);

        Assert.Equal(HttpStatusCode.Created, adjustmentDecrease.StatusCode);

        using var after = await GetMovementReportAsync(client);
        var report = after.RootElement;

        Assert.Equal(
            previous.GetProperty("totalMovements").GetInt32() + 4,
            report.GetProperty("totalMovements").GetInt32());

        Assert.Equal(
            previous.GetProperty("stockInMovements").GetInt32() + 1,
            report.GetProperty("stockInMovements").GetInt32());

        Assert.Equal(
            previous.GetProperty("stockOutMovements").GetInt32() + 1,
            report.GetProperty("stockOutMovements").GetInt32());

        Assert.Equal(
            previous.GetProperty("adjustmentMovements").GetInt32() + 2,
            report.GetProperty("adjustmentMovements").GetInt32());

        Assert.Equal(
            previous.GetProperty("totalUnitsReceived").GetInt32() + 10,
            report.GetProperty("totalUnitsReceived").GetInt32());

        Assert.Equal(
            previous.GetProperty("totalUnitsIssued").GetInt32() + 3,
            report.GetProperty("totalUnitsIssued").GetInt32());

        Assert.Equal(
            previous.GetProperty("netAdjustmentQuantity").GetInt32() + 2,
            report.GetProperty("netAdjustmentQuantity").GetInt32());
    }

    [Fact]
    public async Task StockMovementReport_RespectsDateRange()
    {
        using var client = await CreateAdminClientAsync();

        var productId = await CreateProductAsync(client);

        var fromUtc = DateTime.UtcNow.AddMinutes(-2);
        var toUtc = DateTime.UtcNow.AddMinutes(2);

        var movement = await PostMovementAsync(
            client, productId, 1, 12);

        Assert.Equal(HttpStatusCode.Created, movement.StatusCode);

        var query =
            $"?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            $"&toUtc={Uri.EscapeDataString(toUtc.ToString("O", CultureInfo.InvariantCulture))}";

        using var document = await GetMovementReportAsync(client, query);

        var report = document.RootElement;

        Assert.True(report.GetProperty("totalMovements").GetInt32() >= 1);
        Assert.True(report.GetProperty("stockInMovements").GetInt32() >= 1);

        Assert.NotEqual(
            JsonValueKind.Null,
            report.GetProperty("fromUtc").ValueKind);

        Assert.NotEqual(
            JsonValueKind.Null,
            report.GetProperty("toUtc").ValueKind);
    }

    [Fact]
    public async Task StockMovementReport_RespectsRecentMovementLimit()
    {
        using var client = await CreateAdminClientAsync();

        var productId = await CreateProductAsync(client);

        for (var i = 0; i < 3; i++)
        {
            var movement = await PostMovementAsync(
                client, productId, 1, 1);

            Assert.Equal(HttpStatusCode.Created, movement.StatusCode);
        }

        var fromUtc = DateTime.UtcNow.AddMinutes(-2);
        var toUtc = DateTime.UtcNow.AddMinutes(2);

        var query =
            $"?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            $"&toUtc={Uri.EscapeDataString(toUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            "&take=2";

        using var document = await GetMovementReportAsync(client, query);

        var recent = document.RootElement
            .GetProperty("recentMovements");

        Assert.Equal(2, recent.GetArrayLength());
    }

    [Fact]
    public async Task StockMovementReport_ClampsTakeToMinimumOne()
    {
        using var client = await CreateAdminClientAsync();

        var productId = await CreateProductAsync(client);

        var movement = await PostMovementAsync(
            client, productId, 1, 5);

        Assert.Equal(HttpStatusCode.Created, movement.StatusCode);

        var fromUtc = DateTime.UtcNow.AddMinutes(-2);
        var toUtc = DateTime.UtcNow.AddMinutes(2);

        var query =
            $"?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            $"&toUtc={Uri.EscapeDataString(toUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            "&take=0";

        using var document = await GetMovementReportAsync(client, query);

        Assert.Equal(
            1,
            document.RootElement
                .GetProperty("recentMovements")
                .GetArrayLength());
    }

    [Fact]
    public async Task StockMovementReport_WithInvalidDateRange_ReturnsBadRequest()
    {
        using var client = await CreateAdminClientAsync();

        var fromUtc = DateTime.UtcNow;
        var toUtc = fromUtc.AddDays(-1);

        var query =
            $"?fromUtc={Uri.EscapeDataString(fromUtc.ToString("O", CultureInfo.InvariantCulture))}" +
            $"&toUtc={Uri.EscapeDataString(toUtc.ToString("O", CultureInfo.InvariantCulture))}";

        var response = await client.GetAsync(
            $"/api/dashboard/stock-movements{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();

        Assert.Contains("fromUtc", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("toUtc", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task UnexpectedException_ReturnsSafeProblemDetails()
    {
        using var factory = new ThrowingDashboardWebApplicationFactory();
        using var client = factory.CreateClient();

        var loginResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new
            {
                email = "integration.admin@example.com",
                password = "TestAdmin#12345"
            });

        loginResponse.EnsureSuccessStatusCode();

        using var loginDocument = JsonDocument.Parse(
            await loginResponse.Content.ReadAsStringAsync());

        var token = loginDocument.RootElement
            .GetProperty("token").GetString();

        Assert.False(string.IsNullOrWhiteSpace(token));

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/dashboard/summary");

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

        Assert.Equal(
            "application/problem+json",
            response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();

        Assert.False(
            body.Contains(
                "Sensitive internal exception detail",
                StringComparison.OrdinalIgnoreCase));
    }}

internal sealed class ThrowingDashboardWebApplicationFactory
    : CustomWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDashboardService>();
            services.AddScoped<IDashboardService, ThrowingDashboardService>();
        });
    }
}

internal sealed class ThrowingDashboardService : IDashboardService
{
    private static InvalidOperationException CreateException()
    {
        return new InvalidOperationException(
            "Sensitive internal exception detail");
    }

    public Task<DashboardSummaryDto> GetSummaryAsync()
        => throw CreateException();

    public Task<IReadOnlyList<CategoryInventoryReportDto>>
        GetCategoryReportAsync()
        => throw CreateException();

    public Task<StockMovementReportDto> GetStockMovementReportAsync(
        DateTime? fromUtc,
        DateTime? toUtc,
        int take)
        => throw CreateException();
}
