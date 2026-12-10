using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin,Manager")]
[Route("api/products/bulk-import")]
public class BulkImportController(InventoryDbContext context) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(200)]
    [ProducesResponseType(400)]
    [ProducesResponseType(409)]
    public async Task<IActionResult> Import([FromBody] BulkImportRequest request)
    {
        if (request.Rows is null || request.Rows.Count == 0)
            return BadRequest(new { message = "The spreadsheet contains no rows." });

        if (request.Rows.Count > 1000)
            return BadRequest(new { message = "A maximum of 1,000 rows can be imported at once." });

        var errors = new List<string>();
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < request.Rows.Count; i++)
        {
            var row = request.Rows[i];
            var line = i + 2;

            if (string.IsNullOrWhiteSpace(row.Name) || row.Name.Trim().Length < 2 || row.Name.Trim().Length > 150)
                errors.Add($"Row {line}: Product name must contain 2–150 characters.");

            if (string.IsNullOrWhiteSpace(row.SKU) || row.SKU.Trim().Length < 2 || row.SKU.Trim().Length > 50)
                errors.Add($"Row {line}: SKU must contain 2–50 characters.");
            else if (!seenSkus.Add(row.SKU.Trim()))
                errors.Add($"Row {line}: Duplicate SKU '{row.SKU.Trim()}' in this spreadsheet.");

            if (row.Description?.Length > 500)
                errors.Add($"Row {line}: Description cannot exceed 500 characters.");

            if (row.UnitPrice <= 0 || row.UnitPrice > 999999999)
                errors.Add($"Row {line}: Unit price must be greater than zero.");

            if (row.MinimumStock < 0)
                errors.Add($"Row {line}: Minimum stock cannot be negative.");

            if (row.OpeningQuantity < 0)
                errors.Add($"Row {line}: Opening quantity cannot be negative.");

            if (!string.IsNullOrWhiteSpace(row.Category) && row.Category.Trim().Length > 100)
                errors.Add($"Row {line}: Category cannot exceed 100 characters.");

            if (!string.IsNullOrWhiteSpace(row.Supplier) && row.Supplier.Trim().Length > 150)
                errors.Add($"Row {line}: Supplier cannot exceed 150 characters.");
        }

        if (errors.Count > 0)
            return BadRequest(new { message = "Please correct the spreadsheet errors.", errors });

        await using var transaction = await context.Database.BeginTransactionAsync();

        try
        {
            var categories = await context.Categories.ToListAsync();
            var suppliers = await context.Suppliers.ToListAsync();
            var products = await context.Products.ToListAsync();

            var categoryLookup = new Dictionary<string, Category>(StringComparer.OrdinalIgnoreCase);
            foreach (var category in categories)
                categoryLookup.TryAdd(category.Name.Trim(), category);

            var supplierLookup = new Dictionary<string, Supplier>(StringComparer.OrdinalIgnoreCase);
            foreach (var supplier in suppliers)
                supplierLookup.TryAdd(supplier.CompanyName.Trim(), supplier);

            var productLookup = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
            foreach (var product in products)
                productLookup.TryAdd(product.SKU.Trim(), product);

            var createdCategories = 0;
            var createdSuppliers = 0;
            var createdProducts = 0;
            var updatedProducts = 0;
            var stockMovements = 0;

            foreach (var row in request.Rows)
            {
                var categoryName = row.Category?.Trim();
                var supplierName = row.Supplier?.Trim();

                Category? category = null;
                Supplier? supplier = null;

                if (!string.IsNullOrWhiteSpace(categoryName))
                {
                    if (!categoryLookup.TryGetValue(categoryName, out category))
                    {
                        category = new Category { Name = categoryName };
                        context.Categories.Add(category);
                        categoryLookup.Add(categoryName, category);
                        createdCategories++;
                    }
                    else if (!category.IsActive)
                    {
                        category.IsActive = true;
                    }
                }

                if (!string.IsNullOrWhiteSpace(supplierName))
                {
                    if (!supplierLookup.TryGetValue(supplierName, out supplier))
                    {
                        supplier = new Supplier { CompanyName = supplierName };
                        context.Suppliers.Add(supplier);
                        supplierLookup.Add(supplierName, supplier);
                        createdSuppliers++;
                    }
                    else if (!supplier.IsActive)
                    {
                        supplier.IsActive = true;
                    }
                }

                var sku = row.SKU.Trim();

                if (productLookup.TryGetValue(sku, out var existingProduct))
                {
                    updatedProducts++;

                    if (row.OpeningQuantity > 0)
                    {
                        var previous = existingProduct.QuantityInStock;
                        var next = checked(previous + row.OpeningQuantity);

                        existingProduct.QuantityInStock = next;

                        context.StockMovements.Add(new StockMovement
                        {
                            ProductId = existingProduct.Id,
                            Product = existingProduct,
                            MovementType = StockMovementType.StockIn,
                            QuantityChange = row.OpeningQuantity,
                            PreviousQuantity = previous,
                            NewQuantity = next,
                            ReferenceNumber = "BULK-IMPORT",
                            Notes = "Additional stock received through Excel bulk import.",
                            CreatedAtUtc = DateTime.UtcNow
                        });

                        stockMovements++;
                    }
                }
                else
                {
                    var product = new Product
                    {
                        Name = row.Name.Trim(),
                        SKU = sku,
                        Description = string.IsNullOrWhiteSpace(row.Description)
                            ? null : row.Description.Trim(),
                        UnitPrice = row.UnitPrice,
                        MinimumStockLevel = row.MinimumStock,
                        QuantityInStock = 0,
                        Category = category,
                        Supplier = supplier,
                        CreatedAtUtc = DateTime.UtcNow
                    };

                    context.Products.Add(product);
                    productLookup.Add(sku, product);
                    createdProducts++;
                }
            }

            await context.SaveChangesAsync();

            foreach (var row in request.Rows)
            {
                var sku = row.SKU.Trim();

                if (row.OpeningQuantity <= 0)
                    continue;

                var product = productLookup[sku];

                // New products have not yet received their opening stock movement.
                // Existing products already received their movement above.
                var isNewProduct = products.All(p =>
                    !string.Equals(p.SKU, sku, StringComparison.OrdinalIgnoreCase));

                if (!isNewProduct)
                    continue;

                var previous = product.QuantityInStock;
                var next = checked(previous + row.OpeningQuantity);

                product.QuantityInStock = next;

                context.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    Product = product,
                    MovementType = StockMovementType.StockIn,
                    QuantityChange = row.OpeningQuantity,
                    PreviousQuantity = previous,
                    NewQuantity = next,
                    ReferenceNumber = "BULK-IMPORT",
                    Notes = "Opening stock received through Excel bulk import.",
                    CreatedAtUtc = DateTime.UtcNow
                });

                stockMovements++;
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Bulk import completed successfully.",
                rowsProcessed = request.Rows.Count,
                createdProducts,
                existingProductsUpdated = updatedProducts,
                createdCategories,
                createdSuppliers,
                stockMovements
            });
        }
        catch (OverflowException)
        {
            await transaction.RollbackAsync();
            return BadRequest(new { message = "A stock quantity exceeds the allowed integer range." });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();
            return Conflict(new
            {
                message = "The import could not be saved. Check for duplicate product SKUs, categories or other conflicting records."
            });
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }
}

public class BulkImportRequest
{
    public List<BulkImportRow> Rows { get; set; } = [];
}

public class BulkImportRow
{
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal UnitPrice { get; set; }
    public int MinimumStock { get; set; } = 5;
    public string? Category { get; set; }
    public string? Supplier { get; set; }
    public int OpeningQuantity { get; set; }
}
