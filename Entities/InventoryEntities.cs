namespace ERP.Api.Entities;

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Supplier
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactEmail { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }

    public string? Gstin { get; set; }
    public string? State { get; set; }

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public class Warehouse
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }

    public ICollection<StockItem> StockItems { get; set; } = new List<StockItem>();
}

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    public decimal UnitPrice { get; set; } // configure precision(18,2) in DbContext
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; } = true;

    public string? HsnCode { get; set; } // HSN for goods / SAC for services
    public decimal TaxRatePercent { get; set; }
    public ICollection<StockItem> StockItems { get; set; } = new List<StockItem>();
}

// Tracks quantity of a product at a specific warehouse
public class StockItem
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    public int Quantity { get; set; }
}

public enum StockMovementType
{
    In,
    Out,
    Transfer,
    Adjustment
}

// Audit trail for every stock change (goods received, sales dispatch, transfers, manual adjustments)
public class StockMovement
{
    public int Id { get; set; }

    public int ProductId { get; set; }
    public Product? Product { get; set; }

    public int WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }

    public StockMovementType Type { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; } // e.g. SalesOrder #, PO #
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? CreatedByUserId { get; set; }
}
