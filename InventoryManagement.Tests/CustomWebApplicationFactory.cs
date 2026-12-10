using System.Globalization;
using InventoryManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace InventoryManagement.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection;

    public CustomWebApplicationFactory()
    {
        // Keep SQLite decimal comparisons consistent across regional settings.
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        Environment.SetEnvironmentVariable(
            "ConnectionStrings__DefaultConnection",
            "Data Source=unused-test-database.db");

        Environment.SetEnvironmentVariable(
            "Jwt__Key",
            "InventoryIntegrationTestSigningKey2026-StrongEnough");

        Environment.SetEnvironmentVariable(
            "Jwt__Issuer",
            "InventoryIntegrationTests");

        Environment.SetEnvironmentVariable(
            "Jwt__Audience",
            "InventoryIntegrationTestClient");

        Environment.SetEnvironmentVariable("Jwt__ExpiryMinutes", "60");
        Environment.SetEnvironmentVariable("AdminUser__Email", "integration.admin@example.com");
        Environment.SetEnvironmentVariable("AdminUser__Password", "TestAdmin#12345");
        Environment.SetEnvironmentVariable("AdminUser__FirstName", "Integration");
        Environment.SetEnvironmentVariable("AdminUser__LastName", "Administrator");
        Environment.SetEnvironmentVariable("AdminUser__ResetPassword", "false");

        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((context, configuration) =>
        {
            var testSettings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Data Source=unused-test-database.db",
                ["Jwt:Key"] = "InventoryIntegrationTestSigningKey2026-StrongEnough",
                ["Jwt:Issuer"] = "InventoryIntegrationTests",
                ["Jwt:Audience"] = "InventoryIntegrationTestClient",
                ["Jwt:ExpiryMinutes"] = "60",
                ["AdminUser:Email"] = "integration.admin@example.com",
                ["AdminUser:Password"] = "TestAdmin#12345",
                ["AdminUser:FirstName"] = "Integration",
                ["AdminUser:LastName"] = "Administrator",
                ["AdminUser:ResetPassword"] = "false"
            };

            configuration.AddInMemoryCollection(testSettings);
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<InventoryDbContext>();
            services.RemoveAll<DbContextOptions<InventoryDbContext>>();

            var oldOptions = services
                .Where(descriptor =>
                    descriptor.ServiceType.IsGenericType &&
                    descriptor.ServiceType.GetGenericArguments().Contains(typeof(InventoryDbContext)) &&
                    descriptor.ServiceType.Name.Contains("IDbContextOptionsConfiguration"))
                .ToList();

            foreach (var descriptor in oldOptions)
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<InventoryDbContext>(options =>
            {
                options.UseSqlite(_connection);
            });
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}



