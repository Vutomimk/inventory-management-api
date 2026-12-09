using InventoryManagement.Application.DTOs.StockMovements;

namespace InventoryManagement.Application.Interfaces;

public interface IStockMovementService
{
    Task<StockMovementResponseDto> CreateAsync(CreateStockMovementDto dto);
    Task<IReadOnlyList<StockMovementResponseDto>> GetByProductAsync(int productId);
    Task<IReadOnlyList<StockMovementResponseDto>> GetAllAsync();
}