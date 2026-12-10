using System.ComponentModel.DataAnnotations;
using InventoryManagement.Domain.Entities;

namespace InventoryManagement.Application.DTOs.StockMovements;

public class CreateStockMovementDto
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [EnumDataType(typeof(StockMovementType))]
    public StockMovementType MovementType { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    // Required only when MovementType is Adjustment.
    public bool? AdjustmentIncrease { get; set; }

    [StringLength(100)]
    public string? ReferenceNumber { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}
