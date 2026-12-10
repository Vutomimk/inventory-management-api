using Microsoft.AspNetCore.Authorization;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[Authorize]
[ApiController]
[Route("api/dashboard")]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
public class DashboardController(IDashboardService service)
    : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetSummary()
    {
        return Ok(await service.GetSummaryAsync());
    }

    [HttpGet("categories")]
    [ProducesResponseType(200)]
    public async Task<IActionResult> GetCategories()
    {
        return Ok(await service.GetCategoryReportAsync());
    }

    [HttpGet("stock-movements")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> GetStockMovements(
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        [FromQuery] int take = 10)
    {
        try
        {
            return Ok(await service.GetStockMovementReportAsync(
                fromUtc, toUtc, take));
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}


