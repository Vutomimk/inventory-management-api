using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure.Repositories;

public class StockMovementRepository(InventoryDbContext context)
    : IStockMovementRepository
{
    public async Task<StockMovement> CreateAsync(
        int productId,
        StockMovementType movementType,
        int quantityChange,
        string? referenceNumber,
        string? notes)
    {
        await using var transaction =
            await context.Database.BeginTransactionAsync();

        var product = await context.Products
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null)
            throw new InvalidOperationException("Product not found.");

        var previousQuantity = product.QuantityInStock;
        var newQuantity = checked(previousQuantity + quantityChange);

        if (newQuantity < 0)
            throw new InvalidOperationException(
                "Insufficient stock. This transaction cannot be completed.");

        product.QuantityInStock = newQuantity;

        var movement = new StockMovement
        {
            ProductId = product.Id,
            Product = product,
            MovementType = movementType,
            QuantityChange = quantityChange,
            PreviousQuantity = previousQuantity,
            NewQuantity = newQuantity,
            ReferenceNumber = referenceNumber?.Trim(),
            Notes = notes?.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        context.StockMovements.Add(movement);

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        return movement;
    }

    public async Task<(IReadOnlyList<StockMovement> Items, int TotalCount)>
        GetByProductAsync(int productId, int page, int pageSize)
    {
        var query = context.StockMovements
            .AsNoTracking()
            .Include(m => m.Product)
            .Where(m => m.ProductId == productId);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public async Task<(IReadOnlyList<StockMovement> Items, int TotalCount)>
        GetAllAsync(int page, int pageSize)
    {
        var query = context.StockMovements
            .AsNoTracking()
            .Include(m => m.Product);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }
}
