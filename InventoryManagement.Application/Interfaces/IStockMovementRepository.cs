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

    Task<IReadOnlyList<StockMovement>> GetByProductAsync(int productId);
    Task<IReadOnlyList<StockMovement>> GetAllAsync();
}