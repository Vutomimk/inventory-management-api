using System.ComponentModel.DataAnnotations;

namespace InventoryManagement.API.DTOs.Users;

public class UpdateUserRoleDto
{
    [Required]
    public string Role { get; set; } = string.Empty;
}
