using ERP.Api.Entities;

namespace ERP.Api.DTOs.Inventory;

public record CategoryDto(int Id, string Name, string? Description);
public record CreateCategoryDto(string Name, string? Description);

public record SupplierDto(int Id, string Name, string? ContactEmail, string? Phone, string? Address, string? Gstin, string? State);
public record CreateSupplierDto(string Name, string? ContactEmail, string? Phone, string? Address, string? Gstin, string? State);

public record WarehouseDto(int Id, string Name, string? Location);
public record CreateWarehouseDto(string Name, string? Location);

public record ProductDto(
    int Id, string Sku, string Name, string? Description,
    int CategoryId, string CategoryName,
    int SupplierId, string SupplierName,
    decimal UnitPrice, int ReorderLevel, bool IsActive,
    string? HsnCode, decimal TaxRatePercent,
    int TotalStock);

public record CreateProductDto(
    string Sku, string Name, string? Description,
    int CategoryId, int SupplierId, decimal UnitPrice, int ReorderLevel,
    string? HsnCode, decimal TaxRatePercent);

public record StockLevelDto(int ProductId, string ProductName, int WarehouseId, string WarehouseName, int Quantity);

public record StockMovementRequestDto(int ProductId, int WarehouseId, StockMovementType Type, int Quantity, string? Reference);
