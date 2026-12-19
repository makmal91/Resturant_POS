using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Kitchen.Interfaces;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Application.Tables.DTOs;
using POSSystem.Application.Tables.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class TableManagementService : ITableManagementService
{
    private readonly POSDbContext _context;
    private readonly IModuleSettingService _moduleSettings;
    private readonly IKitchenOrderService _kitchenOrderService;

    public TableManagementService(
        POSDbContext context,
        IModuleSettingService moduleSettings,
        IKitchenOrderService kitchenOrderService)
    {
        _context = context;
        _moduleSettings = moduleSettings;
        _kitchenOrderService = kitchenOrderService;
    }

    public async Task EnsureEnabledAsync(int? branchId)
    {
        var restaurantOn = await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.IsRestaurantEnabled,
            branchId);
        var tablesOn = await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.EnableTableManagement,
            branchId);

        if (!restaurantOn || !tablesOn)
            throw new InvalidOperationException(
                "Table Management is disabled. Enable Restaurant Module and Enable Table Management in Module Settings.");
    }

    public async Task<IReadOnlyList<TableDto>> GetFloorAsync(int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);

        var tables = await _context.Tables
            .AsNoTracking()
            .Where(t => t.BusinessId == businessId && t.BranchId == branchId && !t.IsDeleted)
            .OrderBy(t => t.TableNumber)
            .ThenBy(t => t.Name)
            .ToListAsync();

        var activeOrders = await _context.TableOrders
            .AsNoTracking()
            .Include(o => o.Items.Where(i => !i.IsDeleted))
            .Where(o =>
                o.BusinessId == businessId &&
                o.BranchId == branchId &&
                (o.Status == TableOrderStatus.Open || o.Status == TableOrderStatus.Held))
            .ToListAsync();

        var byTable = activeOrders
            .GroupBy(o => o.TableId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.OpenTime).First());

        return tables.Select(t =>
        {
            byTable.TryGetValue(t.Id, out var order);
            return MapTableDto(t, order);
        }).ToList();
    }

    public async Task<TableDto> CreateTableAsync(CreateTableDto dto)
    {
        await EnsureEnabledAsync(dto.BranchId);

        if (dto.Capacity <= 0)
            throw new InvalidOperationException("Capacity must be greater than zero.");

        var nextNumber = dto.TableNumber ?? await NextTableNumberAsync(dto.BusinessId, dto.BranchId);
        if (await _context.Tables.AnyAsync(t =>
                t.BusinessId == dto.BusinessId &&
                t.BranchId == dto.BranchId &&
                t.TableNumber == nextNumber &&
                !t.IsDeleted))
            throw new InvalidOperationException($"Table number {nextNumber} already exists.");

        var name = string.IsNullOrWhiteSpace(dto.Name) ? $"T-{nextNumber:D2}" : dto.Name.Trim();

        var table = new Table
        {
            Name = name,
            TableNumber = nextNumber,
            Capacity = dto.Capacity,
            Floor = dto.Floor?.Trim() ?? string.Empty,
            Status = TableStatus.Available,
            BusinessId = dto.BusinessId,
            BranchId = dto.BranchId
        };

        _context.Tables.Add(table);
        await _context.SaveChangesAsync();
        return MapTableDto(table, null);
    }

    public async Task<TableDto> UpdateTableAsync(int tableId, UpdateTableDto dto, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var table = await GetTableTrackedAsync(tableId, businessId, branchId);

        if (!string.IsNullOrWhiteSpace(dto.Name))
            table.Name = dto.Name.Trim();
        if (dto.Capacity > 0)
            table.Capacity = dto.Capacity;
        table.Floor = dto.Floor?.Trim() ?? table.Floor;

        if (!string.IsNullOrWhiteSpace(dto.Status) &&
            Enum.TryParse<TableStatus>(dto.Status, true, out var status) &&
            status != TableStatus.Occupied)
        {
            var hasOpen = await HasActiveOrderAsync(tableId, businessId, branchId);
            if (hasOpen && status == TableStatus.Available)
                throw new InvalidOperationException("Close or transfer the active order before marking the table available.");
            table.Status = status;
        }

        await _context.SaveChangesAsync();
        var order = await GetActiveOrderEntityAsync(tableId, businessId, branchId);
        return MapTableDto(table, order);
    }

    public async Task DeleteTableAsync(int tableId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var table = await GetTableTrackedAsync(tableId, businessId, branchId);
        if (await HasActiveOrderAsync(tableId, businessId, branchId))
            throw new InvalidOperationException("Cannot delete a table with an active order.");

        table.IsDeleted = true;
        table.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();
    }

    public async Task<TableOrderDto> OpenTableAsync(int tableId, OpenTableRequest request, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var table = await GetTableTrackedAsync(tableId, businessId, branchId);

        if (await HasActiveOrderAsync(tableId, businessId, branchId))
            throw new InvalidOperationException("Table already has an open or held order.");

        if (table.Status == TableStatus.Maintenance)
            throw new InvalidOperationException("Table is under maintenance.");

        var order = new TableOrder
        {
            TableId = table.Id,
            Status = TableOrderStatus.Open,
            OpenTime = DateTime.UtcNow,
            GuestCount = request.GuestCount,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
            BusinessId = businessId,
            BranchId = branchId
        };

        table.Status = TableStatus.Occupied;
        _context.TableOrders.Add(order);
        await _context.SaveChangesAsync();

        return await MapOrderDtoAsync(order.Id);
    }

    public async Task<TableOrderDto> GetActiveOrderAsync(int tableId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetActiveOrderEntityAsync(tableId, businessId, branchId)
            ?? throw new InvalidOperationException("No active order for this table.");
        return await MapOrderDtoAsync(order.Id);
    }

    public async Task<TableOrderDto> AddItemsAsync(
        int orderId, IReadOnlyList<AddTableOrderItemRequest> items, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);

        if (order.Status == TableOrderStatus.Closed)
            throw new InvalidOperationException("Cannot add items to a closed order.");

        if (items == null || items.Count == 0)
            throw new InvalidOperationException("At least one item is required.");

        foreach (var item in items)
        {
            if (item.ProductId <= 0 || item.Qty <= 0)
                throw new InvalidOperationException("Each item needs a valid product and quantity.");

            var product = await _context.Products
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == item.ProductId && p.BusinessId == businessId && !p.IsDeleted)
                ?? throw new InvalidOperationException($"Product {item.ProductId} not found.");

            var lineTotal = Math.Round(
                (item.UnitPrice * item.Qty) - item.DiscountAmount +
                (((item.UnitPrice * item.Qty) - item.DiscountAmount) * item.TaxPercent / 100m),
                2, MidpointRounding.AwayFromZero);

            order.Items.Add(new TableOrderItem
            {
                ProductId = product.Id,
                VariantId = item.VariantId,
                UnitId = item.UnitId,
                Qty = item.Qty,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                TaxPercent = item.TaxPercent,
                LineTotal = lineTotal,
                ItemNote = string.IsNullOrWhiteSpace(item.ItemNote) ? null : item.ItemNote.Trim()
            });
        }

        if (order.Status == TableOrderStatus.Held)
            order.Status = TableOrderStatus.Open;

        var table = await GetTableTrackedAsync(order.TableId, businessId, branchId);
        table.Status = TableStatus.Occupied;

        await _context.SaveChangesAsync();

        int? firedKitchenOrderId = null;
        try
        {
            var kitchenOrder = await _kitchenOrderService.CreateFromTableItemsAsync(
                order.Id,
                businessId,
                branchId,
                items.Select(i => (i.ProductId, i.Qty, i.ItemNote)).ToList());
            firedKitchenOrderId = kitchenOrder?.Id;
        }
        catch
        {
            // Kitchen fire is optional — never fail table add-items.
        }

        var dto = await MapOrderDtoAsync(order.Id);
        dto.FiredKitchenOrderId = firedKitchenOrderId;
        return dto;
    }

    public async Task<TableOrderDto> HoldOrderAsync(int orderId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        if (order.Status == TableOrderStatus.Closed)
            throw new InvalidOperationException("Cannot hold a closed order.");

        order.Status = TableOrderStatus.Held;
        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(order.Id);
    }

    public async Task<TableOrderDto> ResumeOrderAsync(int orderId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        if (order.Status != TableOrderStatus.Held)
            throw new InvalidOperationException("Only held orders can be resumed.");

        order.Status = TableOrderStatus.Open;
        var table = await GetTableTrackedAsync(order.TableId, businessId, branchId);
        table.Status = TableStatus.Occupied;
        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(order.Id);
    }

    public async Task SettleOrderForSaleAsync(int orderId, int saleInvoiceId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        order.SaleInvoiceId = saleInvoiceId;

        if (order.Status != TableOrderStatus.Closed)
        {
            order.Status = TableOrderStatus.Closed;
            order.CloseTime = DateTime.UtcNow;

            var table = await GetTableTrackedAsync(order.TableId, businessId, branchId);
            if (!await HasActiveOrderAsync(table.Id, businessId, branchId, excludeOrderId: order.Id))
                table.Status = TableStatus.Available;
        }

        await _context.SaveChangesAsync();
    }

    public async Task<TableOrderDto> CloseOrderAsync(int orderId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        if (order.Status == TableOrderStatus.Closed)
            return await MapOrderDtoAsync(order.Id);

        order.Status = TableOrderStatus.Closed;
        order.CloseTime = DateTime.UtcNow;

        var table = await GetTableTrackedAsync(order.TableId, businessId, branchId);
        if (!await HasActiveOrderAsync(table.Id, businessId, branchId, excludeOrderId: order.Id))
            table.Status = TableStatus.Available;

        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(order.Id);
    }

    public async Task<TableOrderDto> TransferTableAsync(
        int orderId, TransferTableRequest request, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        if (order.Status == TableOrderStatus.Closed)
            throw new InvalidOperationException("Cannot transfer a closed order.");

        var source = await GetTableTrackedAsync(order.TableId, businessId, branchId);
        var target = await GetTableTrackedAsync(request.TargetTableId, businessId, branchId);

        if (source.Id == target.Id)
            throw new InvalidOperationException("Source and target table must be different.");

        if (await HasActiveOrderAsync(target.Id, businessId, branchId))
            throw new InvalidOperationException("Target table already has an active order. Use Merge instead.");

        if (target.Status == TableStatus.Maintenance)
            throw new InvalidOperationException("Target table is under maintenance.");

        order.TableId = target.Id;
        target.Status = TableStatus.Occupied;
        source.Status = TableStatus.Available;

        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(order.Id);
    }

    public async Task<TableOrderDto> MergeTablesAsync(
        MergeTablesRequest request, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        if (request.SourceTableId == request.TargetTableId)
            throw new InvalidOperationException("Source and target table must be different.");

        var sourceOrder = await GetActiveOrderEntityAsync(request.SourceTableId, businessId, branchId, tracked: true)
            ?? throw new InvalidOperationException("Source table has no active order.");
        var targetOrder = await GetActiveOrderEntityAsync(request.TargetTableId, businessId, branchId, tracked: true)
            ?? throw new InvalidOperationException("Target table has no active order.");

        await _context.Entry(sourceOrder).Collection(o => o.Items).LoadAsync();
        await _context.Entry(targetOrder).Collection(o => o.Items).LoadAsync();

        foreach (var item in sourceOrder.Items.Where(i => !i.IsDeleted))
        {
            targetOrder.Items.Add(new TableOrderItem
            {
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                UnitId = item.UnitId,
                Qty = item.Qty,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                TaxPercent = item.TaxPercent,
                LineTotal = item.LineTotal,
                ItemNote = item.ItemNote
            });
            item.IsDeleted = true;
        }

        sourceOrder.Status = TableOrderStatus.Closed;
        sourceOrder.CloseTime = DateTime.UtcNow;
        sourceOrder.MergedIntoOrderId = targetOrder.Id;
        targetOrder.Status = TableOrderStatus.Open;

        var sourceTable = await GetTableTrackedAsync(request.SourceTableId, businessId, branchId);
        var targetTable = await GetTableTrackedAsync(request.TargetTableId, businessId, branchId);
        sourceTable.Status = TableStatus.Available;
        targetTable.Status = TableStatus.Occupied;

        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(targetOrder.Id);
    }

    public async Task<TableOrderDto> SplitBillAsync(
        int orderId, SplitBillRequest request, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);

        var splitEnabled = await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.EnableSplitBill,
            branchId);
        if (!splitEnabled)
            throw new InvalidOperationException("Split Bill is disabled in Module Settings.");

        if (request.ItemIds == null || request.ItemIds.Count == 0)
            throw new InvalidOperationException("Select at least one item to split.");

        var order = await GetOrderTrackedAsync(orderId, businessId, branchId);
        await _context.Entry(order).Collection(o => o.Items).LoadAsync();

        var moving = order.Items.Where(i => !i.IsDeleted && request.ItemIds.Contains(i.Id)).ToList();
        if (moving.Count == 0)
            throw new InvalidOperationException("No matching items found to split.");

        if (moving.Count == order.Items.Count(i => !i.IsDeleted))
            throw new InvalidOperationException("Cannot split all items. Leave at least one item on the original bill.");

        Table targetTable;
        if (request.TargetTableId.HasValue && request.TargetTableId.Value > 0)
        {
            targetTable = await GetTableTrackedAsync(request.TargetTableId.Value, businessId, branchId);
            if (await HasActiveOrderAsync(targetTable.Id, businessId, branchId))
                throw new InvalidOperationException("Target table already has an active order.");
        }
        else
        {
            targetTable = await GetTableTrackedAsync(order.TableId, businessId, branchId);
        }

        var newOrder = new TableOrder
        {
            TableId = targetTable.Id,
            Status = TableOrderStatus.Open,
            OpenTime = DateTime.UtcNow,
            GuestCount = order.GuestCount,
            Notes = $"Split from order #{order.Id}",
            SplitFromOrderId = order.Id,
            BusinessId = businessId,
            BranchId = branchId
        };

        foreach (var item in moving)
        {
            newOrder.Items.Add(new TableOrderItem
            {
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                UnitId = item.UnitId,
                Qty = item.Qty,
                UnitPrice = item.UnitPrice,
                DiscountAmount = item.DiscountAmount,
                TaxPercent = item.TaxPercent,
                LineTotal = item.LineTotal,
                ItemNote = item.ItemNote
            });
            item.IsDeleted = true;
        }

        targetTable.Status = TableStatus.Occupied;
        _context.TableOrders.Add(newOrder);
        await _context.SaveChangesAsync();
        return await MapOrderDtoAsync(newOrder.Id);
    }

    public async Task ReserveTableAsync(int tableId, ReserveTableRequest request, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var table = await GetTableTrackedAsync(tableId, businessId, branchId);
        if (await HasActiveOrderAsync(tableId, businessId, branchId))
            throw new InvalidOperationException("Cannot reserve a table with an active order.");

        table.Status = TableStatus.Reserved;
        await _context.SaveChangesAsync();
    }

    public async Task UnreserveTableAsync(int tableId, int businessId, int branchId)
    {
        await EnsureEnabledAsync(branchId);
        var table = await GetTableTrackedAsync(tableId, businessId, branchId);
        if (table.Status != TableStatus.Reserved)
            throw new InvalidOperationException("Table is not reserved.");

        table.Status = TableStatus.Available;
        await _context.SaveChangesAsync();
    }

    private async Task<int> NextTableNumberAsync(int businessId, int branchId)
    {
        var max = await _context.Tables
            .Where(t => t.BusinessId == businessId && t.BranchId == branchId && !t.IsDeleted)
            .Select(t => (int?)t.TableNumber)
            .MaxAsync();
        return (max ?? 0) + 1;
    }

    private async Task<Table> GetTableTrackedAsync(int tableId, int businessId, int branchId)
    {
        return await _context.Tables
            .FirstOrDefaultAsync(t =>
                t.Id == tableId && t.BusinessId == businessId && t.BranchId == branchId && !t.IsDeleted)
            ?? throw new InvalidOperationException("Table not found.");
    }

    private async Task<bool> HasActiveOrderAsync(int tableId, int businessId, int branchId, int? excludeOrderId = null)
    {
        return await _context.TableOrders.AnyAsync(o =>
            o.TableId == tableId &&
            o.BusinessId == businessId &&
            o.BranchId == branchId &&
            (o.Status == TableOrderStatus.Open || o.Status == TableOrderStatus.Held) &&
            (!excludeOrderId.HasValue || o.Id != excludeOrderId.Value));
    }

    private async Task<TableOrder?> GetActiveOrderEntityAsync(
        int tableId, int businessId, int branchId, bool tracked = false)
    {
        var query = tracked ? _context.TableOrders.AsQueryable() : _context.TableOrders.AsNoTracking();
        return await query
            .Where(o =>
                o.TableId == tableId &&
                o.BusinessId == businessId &&
                o.BranchId == branchId &&
                (o.Status == TableOrderStatus.Open || o.Status == TableOrderStatus.Held))
            .OrderByDescending(o => o.OpenTime)
            .FirstOrDefaultAsync();
    }

    private async Task<TableOrder> GetOrderTrackedAsync(int orderId, int businessId, int branchId)
    {
        return await _context.TableOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o =>
                o.Id == orderId && o.BusinessId == businessId && o.BranchId == branchId)
            ?? throw new InvalidOperationException("Table order not found.");
    }

    private static TableDto MapTableDto(Table table, TableOrder? order)
    {
        var items = order?.Items.Where(i => !i.IsDeleted).ToList() ?? new List<TableOrderItem>();
        return new TableDto
        {
            Id = table.Id,
            Name = string.IsNullOrWhiteSpace(table.Name) ? $"T-{table.TableNumber:D2}" : table.Name,
            TableNumber = table.TableNumber,
            Capacity = table.Capacity,
            Status = order?.Status == TableOrderStatus.Held ? "Held" : table.Status.ToString(),
            Floor = table.Floor,
            BranchId = table.BranchId,
            ActiveOrderId = order?.Id,
            ItemCount = items.Count,
            OrderTotal = items.Sum(i => i.LineTotal),
            OpenTime = order?.OpenTime
        };
    }

    private async Task<TableOrderDto> MapOrderDtoAsync(int orderId)
    {
        var order = await _context.TableOrders
            .AsNoTracking()
            .Include(o => o.Table)
            .Include(o => o.Items.Where(i => !i.IsDeleted))
                .ThenInclude(i => i.Product)
            .Include(o => o.Items.Where(i => !i.IsDeleted))
                .ThenInclude(i => i.Variant)
            .Include(o => o.Items.Where(i => !i.IsDeleted))
                .ThenInclude(i => i.Unit)
            .FirstAsync(o => o.Id == orderId);

        var items = order.Items.Where(i => !i.IsDeleted).ToList();
        return new TableOrderDto
        {
            Id = order.Id,
            TableId = order.TableId,
            TableName = string.IsNullOrWhiteSpace(order.Table.Name)
                ? $"T-{order.Table.TableNumber:D2}"
                : order.Table.Name,
            Status = order.Status.ToString(),
            OpenTime = order.OpenTime,
            CloseTime = order.CloseTime,
            GuestCount = order.GuestCount,
            Notes = order.Notes,
            SubTotal = items.Sum(i => i.LineTotal),
            Items = items.Select(i => new TableOrderItemDto
            {
                Id = i.Id,
                ProductId = i.ProductId,
                ProductName = i.Product?.ProductName ?? string.Empty,
                VariantId = i.VariantId,
                VariantName = i.Variant?.VariantName,
                UnitId = i.UnitId,
                UnitName = i.Unit?.UnitName,
                Qty = i.Qty,
                UnitPrice = i.UnitPrice,
                DiscountAmount = i.DiscountAmount,
                TaxPercent = i.TaxPercent,
                LineTotal = i.LineTotal,
                ItemNote = i.ItemNote
            }).ToList()
        };
    }
}
