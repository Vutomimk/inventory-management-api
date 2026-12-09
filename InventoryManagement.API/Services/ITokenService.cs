using InventoryManagement.Infrastructure.Identity;

namespace InventoryManagement.API.Services;

public interface ITokenService
{
    string CreateToken(
        ApplicationUser user,
        IList<string> roles,
        out DateTime expiresAtUtc);
}
