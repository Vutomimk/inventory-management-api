using Microsoft.AspNetCore.Authorization;
using InventoryManagement.Application.DTOs.Suppliers;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[Authorize]
[ApiController]
[Route("api/suppliers")]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class SuppliersController(ISupplierService service) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> Create(CreateSupplierDto dto)
    {
        var supplier = await service.CreateAsync(dto);
        return StatusCode(201, supplier);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPatch("{id:int}/deactivate")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Deactivate(int id)
    {
        var success = await service.DeactivateAsync(id);

        if (!success)
            return NotFound(new { message = "Supplier not found." });

        return Ok(new { message = "Supplier deactivated successfully." });
    }
}


