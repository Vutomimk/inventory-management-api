using InventoryManagement.Application.DTOs.Products;
using InventoryManagement.Application.DTOs.StockMovements;

namespace InventoryManagement.Application.Interfaces;

public interface IStockMovementService
{
    Task<StockMovementResponseDto> CreateAsync(CreateStockMovementDto dto);

    Task<PagedResult<StockMovementResponseDto>> GetByProductAsync(
        int productId, int page, int pageSize);

    Task<PagedResult<StockMovementResponseDto>> GetAllAsync(
        int page, int pageSize);
}
