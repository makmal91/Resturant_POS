using POSSystem.Domain;

namespace POSSystem.Application.Tables.DTOs;

public class TableDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int TableNumber { get; set; }
    public int Capacity { get; set; }
    public string Status { get; set; } = nameof(TableStatus.Available);
    public string Floor { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public int? ActiveOrderId { get; set; }
    public int ItemCount { get; set; }
    public decimal OrderTotal { get; set; }
    public DateTime? OpenTime { get; set; }
}

public class CreateTableDto
{
    public string Name { get; set; } = string.Empty;
    public int? TableNumber { get; set; }
    public int Capacity { get; set; } = 4;
    public string Floor { get; set; } = string.Empty;
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
}

public class UpdateTableDto
{
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; } = 4;
    public string Floor { get; set; } = string.Empty;
    public string? Status { get; set; }
}

public class TableOrderItemDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int? VariantId { get; set; }
    public string? VariantName { get; set; }
    public int? UnitId { get; set; }
    public string? UnitName { get; set; }
    public decimal Qty { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public decimal LineTotal { get; set; }
    public string? ItemNote { get; set; }
}

public class TableOrderDto
{
    public int Id { get; set; }
    public int TableId { get; set; }
    public string TableName { get; set; } = string.Empty;
    public string Status { get; set; } = nameof(TableOrderStatus.Open);
    public DateTime OpenTime { get; set; }
    public DateTime? CloseTime { get; set; }
    public int? GuestCount { get; set; }
    public string? Notes { get; set; }
    public decimal SubTotal { get; set; }
    public List<TableOrderItemDto> Items { get; set; } = new();
    /// <summary>Set when Add Items just created a kitchen ticket (for KOT print).</summary>
    public int? FiredKitchenOrderId { get; set; }
}

public class OpenTableRequest
{
    public int? GuestCount { get; set; }
    public string? Notes { get; set; }
}

public class AddTableOrderItemRequest
{
    public int ProductId { get; set; }
    public int? VariantId { get; set; }
    public int? UnitId { get; set; }
    public decimal Qty { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxPercent { get; set; }
    public string? ItemNote { get; set; }
}

public class TransferTableRequest
{
    public int TargetTableId { get; set; }
}

public class MergeTablesRequest
{
    public int SourceTableId { get; set; }
    public int TargetTableId { get; set; }
}

public class SplitBillRequest
{
    public List<int> ItemIds { get; set; } = new();
    public int? TargetTableId { get; set; }
}

public class ReserveTableRequest
{
    public string? Notes { get; set; }
}
