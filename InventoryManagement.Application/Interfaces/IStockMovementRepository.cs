using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Interfaces;

public interface IStockMovementRepository
{
    Task<StockMovement> CreateAsync(
        int productId,
        StockMovementType movementType,
        int quantityChange,
        string? referenceNumber,
        string? notes);

    Task<(IReadOnlyList<StockMovement> Items, int TotalCount)>
        GetByProductAsync(int productId, int page, int pageSize);

    Task<(IReadOnlyList<StockMovement> Items, int TotalCount)>
        GetAllAsync(int page, int pageSize);
}
