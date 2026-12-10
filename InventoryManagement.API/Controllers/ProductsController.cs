using Microsoft.AspNetCore.Authorization;
using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Text;

namespace InventoryManagement.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[ProducesResponseType(401)]
[ProducesResponseType(403)]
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
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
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
    [ProducesResponseType(200)]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetLowStock()
        => Ok(await productService.GetLowStockAsync());

    [HttpGet("out-of-stock")]
    [ProducesResponseType(200)]
    public async Task<ActionResult<IReadOnlyList<ProductResponseDto>>> GetOutOfStock()
        => Ok(await productService.GetOutOfStockAsync());

    [HttpGet("export/csv")]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] string? search,
        [FromQuery] decimal? minPrice,
        [FromQuery] decimal? maxPrice,
        [FromQuery] bool? inStockOnly,
        [FromQuery] int? categoryId,
        [FromQuery] string sortBy = "name",
        [FromQuery] bool sortDescending = false)
    {
        if (minPrice < 0 || maxPrice < 0 ||
            (minPrice.HasValue && maxPrice.HasValue &&
             minPrice.Value > maxPrice.Value) ||
            (categoryId.HasValue && categoryId.Value <= 0) ||
            !AllowedSortFields.Contains(sortBy, StringComparer.OrdinalIgnoreCase))
        {
            return BadRequest(new { message = "Invalid export filters." });
        }

        var products = new List<ProductResponseDto>();
        var page = 1;
        const int pageSize = 100;

        while (true)
        {
            var result = await productService.GetAllAsync(
                search, minPrice, maxPrice, inStockOnly,
                categoryId, sortBy, sortDescending, page, pageSize);

            products.AddRange(result.Items);

            if (products.Count >= result.TotalCount || result.Items.Count == 0)
                break;

            page++;
        }

        var csv = new StringBuilder();
        csv.AppendLine("ID,Name,SKU,Description,Unit Price,Quantity In Stock,Minimum Stock,Category,Supplier,Created At UTC");

        foreach (var p in products)
        {
            csv.AppendLine(string.Join(",", new[]
            {
                p.Id.ToString(CultureInfo.InvariantCulture),
                EscapeCsv(p.Name),
                EscapeCsv(p.SKU),
                EscapeCsv(p.Description ?? ""),
                p.UnitPrice.ToString(CultureInfo.InvariantCulture),
                p.QuantityInStock.ToString(CultureInfo.InvariantCulture),
                p.MinimumStockLevel.ToString(CultureInfo.InvariantCulture),
                EscapeCsv(p.CategoryName ?? ""),
                EscapeCsv(p.SupplierName ?? ""),
                EscapeCsv(p.CreatedAtUtc.ToString("O", CultureInfo.InvariantCulture))
            }));
        }

        var bytes = Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(csv.ToString()))
            .ToArray();

        return File(bytes, "text/csv; charset=utf-8",
            $"products-{DateTime.UtcNow:yyyyMMddHHmmss}.csv");
    }

    private static string EscapeCsv(string value)
    {
        if (value.Length > 0 && "=+-@".Contains(value[0]))
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
    [HttpGet("{id:int}")]
    [ProducesResponseType(200)]
    [ProducesResponseType(404)]
    public async Task<ActionResult<ProductResponseDto>> GetProduct(int id)
    {
        var product = await productService.GetByIdAsync(id);

        if (product is null)
            return NotFound(new { message = "Product not found." });

        return Ok(product);
    }

    [Authorize(Roles = "Admin,Manager")]
    [HttpPost]
    [ProducesResponseType(201)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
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
    [ProducesResponseType(204)]
    [ProducesResponseType(400)]
    [ProducesResponseType(404)]
    [ProducesResponseType(409)]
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
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var deleted = await productService.DeleteAsync(id);

        if (!deleted)
            return NotFound(new { message = "Product not found." });

        return NoContent();
    }
}






