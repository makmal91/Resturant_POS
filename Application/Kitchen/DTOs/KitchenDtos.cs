namespace POSSystem.Application.Kitchen.DTOs;

public class KitchenSectionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int DisplayOrder { get; set; }
}

public class KitchenBoardItemDto
{
    public int ItemId { get; set; }
    public int KitchenOrderId { get; set; }
    public int? SaleInvoiceId { get; set; }
    public int? TableOrderId { get; set; }
    public string? TableName { get; set; }
    public string TicketNo { get; set; } = string.Empty;
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public string? Notes { get; set; }
    public string Status { get; set; } = "Pending";
    public string OrderStatus { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; }
    public int? KitchenSectionId { get; set; }
    public string KitchenSection { get; set; } = "General";
}

public class KitchenStationDto
{
    public string KitchenStation { get; set; } = "General";
    public int? KitchenSectionId { get; set; }
    public List<KitchenBoardItemDto> Items { get; set; } = new();
}

public class KitchenBoardDto
{
    public bool Enabled { get; set; }
    public bool KotPrintEnabled { get; set; }
    public List<KitchenStationDto> Stations { get; set; } = new();
}

public class UpdateKitchenStatusRequest
{
    public string Status { get; set; } = string.Empty;
}

public class KitchenKotDto
{
    public int KitchenOrderId { get; set; }
    public string TicketNo { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? InvoiceNo { get; set; }
    public string? TableName { get; set; }
    public string? WaiterName { get; set; }
    public List<KitchenKotSectionDto> Sections { get; set; } = new();
}

public class KitchenKotSectionDto
{
    public string SectionName { get; set; } = "General";
    public List<KitchenKotLineDto> Lines { get; set; } = new();
}

public class KitchenKotLineDto
{
    public string ProductName { get; set; } = string.Empty;
    public decimal Qty { get; set; }
    public string? Notes { get; set; }
}

public class FireKitchenItemsRequest
{
    public int BusinessId { get; set; }
    public int BranchId { get; set; }
    public int? SaleInvoiceId { get; set; }
    public int? TableOrderId { get; set; }
    public List<FireKitchenItemLine> Items { get; set; } = new();
}

public class FireKitchenItemLine
{
    public int ProductId { get; set; }
    public decimal Qty { get; set; }
    public string? Notes { get; set; }
}
