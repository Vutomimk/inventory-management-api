using InventoryManagement.Application.DTOs.Suppliers;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[ApiController]
[Route("api/suppliers")]
public class SuppliersController(ISupplierService service) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSupplierDto dto)
    {
        var supplier = await service.CreateAsync(dto);
        return StatusCode(201, supplier);
    }

    [HttpPatch("{id:int}/deactivate")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var success = await service.DeactivateAsync(id);

        if (!success)
            return NotFound(new { message = "Supplier not found." });

        return Ok(new { message = "Supplier deactivated successfully." });
    }
}