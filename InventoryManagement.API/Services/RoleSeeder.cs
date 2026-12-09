using InventoryManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace InventoryManagement.API.Services;

public static class RoleSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();

        var serviceProvider = scope.ServiceProvider;
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = serviceProvider.GetRequiredService<IConfiguration>();

        string[] roles = ["Admin", "Manager", "Staff"];

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(new IdentityRole<int>(role));

                if (!result.Succeeded)
                    throw new InvalidOperationException($"Could not create role {role}.");
            }
        }

        var email = configuration["AdminUser:Email"];
        var password = configuration["AdminUser:Password"];
        var firstName = configuration["AdminUser:FirstName"];
        var lastName = configuration["AdminUser:LastName"];
        var resetPassword = configuration.GetValue<bool>("AdminUser:ResetPassword");

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(firstName) ||
            string.IsNullOrWhiteSpace(lastName))
        {
            throw new InvalidOperationException("Admin configuration is incomplete.");
        }

        email = email.Trim().ToLowerInvariant();

        var admin = await userManager.FindByEmailAsync(email);

        if (admin == null)
        {
            admin = new ApplicationUser
            {
                FirstName = firstName.Trim(),
                LastName = lastName.Trim(),
                Email = email,
                UserName = email,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAtUtc = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(admin, password);

            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin creation failed: {errors}");
            }
        }
        else if (resetPassword)
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(admin);
            var resetResult = await userManager.ResetPasswordAsync(admin, token, password);

            if (!resetResult.Succeeded)
            {
                var errors = string.Join("; ", resetResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Admin password reset failed: {errors}");
            }
        }

        if (!admin.IsActive)
        {
            admin.IsActive = true;
            await userManager.UpdateAsync(admin);
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(admin, "Admin");

            if (!roleResult.Succeeded)
                throw new InvalidOperationException("Could not assign Admin role.");
        }
    }
}