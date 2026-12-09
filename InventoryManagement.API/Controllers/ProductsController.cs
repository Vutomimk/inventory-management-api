using Microsoft.AspNetCore.Authorization;
using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class ProductsController(IProductService productService) : ControllerBase
{
    private static readonly string[] AllowedSortFields =
    [
        "name",
        "sku",
        "price",
        "quantityInStock",
        "createdAtUtc"
    ];

    [HttpGet]
    public async Task<ActionResult<PagedResult<ProductResponseDto>>> GetProducts(
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? inStockOnly,
        [FromQuery] int? categoryId,
        [FromQuery] string sortBy = "name",
        [FromQuery] bool sortDescending = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        if (minPrice < 0 || maxPrice < 0)
            return BadRequest(new { message = "Prices cannot be negative." });

        if (minPrice.HasValue && maxPrice.HasValue &&
            minPrice.Value > maxPrice.Value)
            return BadRequest(new {
                message = "Minimum price cannot exceed maximum price."
            });

        if (categoryId.HasValue && categoryId.Value <= 0)
            return BadRequest(new { message = "Category ID must be greater than zero." });

        if (!AllowedSortFields.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new {
                message = "Invalid sortBy field. Allowed values: name, sku, price, quantityInStock, createdAtUtc."
            });

        var products = await productService.GetAllAsync(
            search, minPrice, maxPrice, inStockOnly,
            categoryId, sortBy, sortDescending, page, pageSize);

        return Ok(products);
    }

    [HttpGet("low-stock")]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetLowStock()
        => Ok(await productService.GetLowStockAsync());

    [HttpGet("out-of-stock")]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetOutOfStock()
        => Ok(await productService.GetOutOfStockAsync());

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductResponseDto>> GetProduct(int id)
    {
        var product = await productService.GetByIdAsync(id);

        if (product is null)
            return NotFound(new { message = "Product not found." });

        return Ok(product);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    public async Task<ActionResult<ProductResponseDto>> CreateProduct(
        CreateProductDto dto)
    {
        try
        {
            var product = await productService.CreateAsync(dto);
            return CreatedAtAction(nameof(GetProduct),
                new { id = product.Id }, product);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, UpdateProductDto dto)
    {
        try
        {
            var updated = await productService.UpdateAsync(id, dto);

            if (!updated)
                return NotFound(new { message = "Product not found." });

            return NoContent();
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var deleted = await productService.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { message = "Product not found." });

        return NoContent();
    }
}
