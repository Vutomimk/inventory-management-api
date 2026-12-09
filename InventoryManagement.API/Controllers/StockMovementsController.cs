using Microsoft.AspNetCore.Authorization;
using InventoryManagement.Application.DTOs.StockMovements;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[Authorize]
[ApiController]
[Route("api/stockmovements")]
public class StockMovementsController(IStockMovementService service)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await service.GetAllAsync());
    }

    [HttpGet("product/{productId:int}")]
    public async Task<IActionResult> GetByProduct(int productId)
    {
        if (productId <= 0)
            return BadRequest(new { message = "Invalid product ID." });

        return Ok(await service.GetByProductAsync(productId));
    }

    [Authorize(Roles = "Admin,Manager,Staff")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStockMovementDto dto)
    {
        try
        {
            var movement = await service.CreateAsync(dto);
            return StatusCode(201, movement);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (OverflowException)
        {
            return BadRequest(new { message = "The resulting stock quantity is outside the supported range." });
        }
    }
}
