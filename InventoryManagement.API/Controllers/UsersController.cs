using System.Security.Claims;
using InventoryManagement.API.DTOs.Users;
using InventoryManagement.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[Authorize(Roles = "Admin")]
[ApiController]
[Route("api/users")]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class UsersController(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<int>> roleManager) : ControllerBase
{
    private static readonly string[] AllowedRoles = ["Admin", "Manager", "Staff"];

    [HttpGet]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetAll()
    {
        var users = userManager.Users
            .OrderBy(user => user.LastName)
            .ThenBy(user => user.FirstName)
            .ToList();

        var result = new List<UserResponseDto>();

        foreach (var user in users)
            result.Add(await ToResponseAsync(user));

        return Ok(result);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(int id)
    {
        var user = await userManager.FindByIdAsync(id.ToString());

        if (user is null)
            return NotFound(new { message = "User not found." });

        return Ok(await ToResponseAsync(user));
    }

    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Create(CreateUserDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();

        if (!AllowedRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Role must be Admin, Manager or Staff." });

        var role = AllowedRoles.First(value =>
            value.Equals(dto.Role, StringComparison.OrdinalIgnoreCase));

        if (!await roleManager.RoleExistsAsync(role))
            return BadRequest(new { message = "The selected role does not exist." });

        if (await userManager.FindByEmailAsync(email) is not null)
            return Conflict(new { message = "An account with this email already exists." });

        var user = new ApplicationUser
        {
            FirstName = dto.FirstName.Trim(),
            LastName = dto.LastName.Trim(),
            Email = email,
            UserName = email,
            IsActive = true,
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, dto.Password);

        if (!createResult.Succeeded)
        {
            return BadRequest(new
            {
                message = "The account could not be created.",
                errors = createResult.Errors.Select(error => error.Description)
            });
        }

        var roleResult = await userManager.AddToRoleAsync(user, role);

        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return StatusCode(500, new { message = "The account role could not be assigned." });
        }

        var response = await ToResponseAsync(user);

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, response);
    }

    [HttpPut("{id:int}/role")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UpdateRole(int id, UpdateUserRoleDto dto)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (currentUserId == id.ToString())
            return Conflict(new { message = "You cannot change your own administrator role." });

        if (!AllowedRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Role must be Admin, Manager or Staff." });

        var role = AllowedRoles.First(value =>
            value.Equals(dto.Role, StringComparison.OrdinalIgnoreCase));

        if (!await roleManager.RoleExistsAsync(role))
            return BadRequest(new { message = "The selected role does not exist." });

        var user = await userManager.FindByIdAsync(id.ToString());

        if (user is null)
            return NotFound(new { message = "User not found." });

        var existingRoles = await userManager.GetRolesAsync(user);

        if (existingRoles.Contains("Admin") && role != "Admin" &&
            !await HasAnotherActiveAdminAsync(user.Id))
        {
            return Conflict(new { message = "You cannot remove the last active administrator." });
        }

        var removeResult = await userManager.RemoveFromRolesAsync(user, existingRoles);

        if (!removeResult.Succeeded)
            return BadRequest(new { message = "The existing role could not be removed." });

        var addResult = await userManager.AddToRoleAsync(user, role);

        if (!addResult.Succeeded)
        {
            await userManager.AddToRolesAsync(user, existingRoles);
            return BadRequest(new { message = "The new role could not be assigned." });
        }

        return Ok(await ToResponseAsync(user));
    }

    [HttpPatch("{id:int}/status")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> UpdateStatus(int id, UpdateUserStatusDto dto)
    {
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!dto.IsActive && currentUserId == id.ToString())
            return Conflict(new { message = "You cannot deactivate your own account." });

        var user = await userManager.FindByIdAsync(id.ToString());

        if (user is null)
            return NotFound(new { message = "User not found." });

        if (!dto.IsActive && user.IsActive &&
            await userManager.IsInRoleAsync(user, "Admin") &&
            !await HasAnotherActiveAdminAsync(user.Id))
        {
            return Conflict(new { message = "You cannot deactivate the last active administrator." });
        }

        user.IsActive = dto.IsActive;

        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
            return BadRequest(new { message = "The account status could not be updated." });

        return Ok(await ToResponseAsync(user));
    }

    private async Task<bool> HasAnotherActiveAdminAsync(int excludedUserId)
    {
        var admins = await userManager.GetUsersInRoleAsync("Admin");

        return admins.Any(admin =>
            admin.Id != excludedUserId && admin.IsActive);
    }

    private async Task<UserResponseDto> ToResponseAsync(ApplicationUser user)
    {
        return new UserResponseDto
        {
            Id = user.Id,
            FirstName = user.FirstName,
            LastName = user.LastName,
            Email = user.Email ?? string.Empty,
            IsActive = user.IsActive,
            CreatedAtUtc = user.CreatedAtUtc,
            Roles = await userManager.GetRolesAsync(user)
        };
    }
}
