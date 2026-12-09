using InventoryManagement.Application.DTOs.StockMovements;
using InventoryManagement.Application.Interfaces;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.Services;

public class StockMovementService(IStockMovementRepository repository)
    : IStockMovementService
{
    public async Task<StockMovementResponseDto> CreateAsync(
        CreateStockMovementDto dto)
    {
        if (!Enum.IsDefined(typeof(StockMovementType), dto.MovementType))
            throw new InvalidOperationException("Invalid stock movement type.");

        if (dto.Quantity <= 0)
            throw new InvalidOperationException("Quantity must be greater than zero.");

        int quantityChange = dto.MovementType switch
        {
            StockMovementType.StockIn => dto.Quantity,
            StockMovementType.StockOut => -dto.Quantity,
            StockMovementType.Adjustment when dto.AdjustmentIncrease.HasValue =>
                dto.AdjustmentIncrease.Value ? dto.Quantity : -dto.Quantity,
            StockMovementType.Adjustment =>
                throw new InvalidOperationException(
                    "Specify whether the adjustment increases or decreases stock."),
            _ => throw new InvalidOperationException("Unsupported movement type.")
        };

        var movement = await repository.CreateAsync(
            dto.ProductId,
            dto.MovementType,
            quantityChange,
            dto.ReferenceNumber,
            dto.Notes);

        return Map(movement);
    }

    public async Task<IReadOnlyList<StockMovementResponseDto>> GetByProductAsync(
        int productId)
    {
        var movements = await repository.GetByProductAsync(productId);
        return movements.Select(Map).ToList();
    }

    public async Task<IReadOnlyList<StockMovementResponseDto>> GetAllAsync()
    {
        var movements = await repository.GetAllAsync();
        return movements.Select(Map).ToList();
    }

    private static StockMovementResponseDto Map(StockMovement movement) => new()
    {
        Id = movement.Id,
        ProductId = movement.ProductId,
        ProductName = movement.Product.Name,
        SKU = movement.Product.SKU,
        MovementType = movement.MovementType,
        QuantityChange = movement.QuantityChange,
        PreviousQuantity = movement.PreviousQuantity,
        NewQuantity = movement.NewQuantity,
        ReferenceNumber = movement.ReferenceNumber,
        Notes = movement.Notes,
        CreatedAtUtc = movement.CreatedAtUtc
    };
}