using Microsoft.EntityFrameworkCore;
using POSSystem.Application.Common.Constants;
using POSSystem.Application.Kitchen.DTOs;
using POSSystem.Application.Kitchen.Interfaces;
using POSSystem.Application.ModuleSettings.Interfaces;
using POSSystem.Domain;
using POSSystem.Infrastructure.Data;

namespace POSSystem.Infrastructure.Services;

public class KitchenOrderService : IKitchenOrderService
{
    private readonly POSDbContext _context;
    private readonly IModuleSettingService _moduleSettings;

    public KitchenOrderService(POSDbContext context, IModuleSettingService moduleSettings)
    {
        _context = context;
        _moduleSettings = moduleSettings;
    }

    public async Task<bool> IsKitchenEnabledAsync(int? branchId)
    {
        var restaurantOn = await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.IsRestaurantEnabled,
            branchId);
        if (!restaurantOn) return false;

        return await _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.EnableKitchenOrder,
            branchId);
    }

    public Task<bool> IsKotPrintEnabledAsync(int? branchId) =>
        _moduleSettings.GetBool(
            ModuleSettingKeys.Restaurant,
            ModuleSettingKeys.RestaurantSettings.EnableKotPrint,
            branchId);

    public async Task<KitchenOrder?> CreateFromSaleAsync(SaleInvoice invoice)
    {
        if (!await IsKitchenEnabledAsync(invoice.BranchId))
            return null;

        var productIds = invoice.Items.Where(i => !i.IsDeleted).Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
            return null;

        var kitchenProductIds = await _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.IsKitchenItem == true)
            .Select(p => p.Id)
            .ToListAsync();

        var kitchenItems = invoice.Items
            .Where(i => !i.IsDeleted && kitchenProductIds.Contains(i.ProductId))
            .ToList();

        if (kitchenItems.Count == 0)
            return null;

        var existing = await _context.KitchenOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderId == invoice.Id);
        if (existing != null)
            return existing;

        var order = new KitchenOrder
        {
            OrderId = invoice.Id,
            TicketNo = BuildTicketNo(),
            Status = KitchenOrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            BusinessId = invoice.BusinessId,
            BranchId = invoice.BranchId,
            Items = kitchenItems.Select(i => new KitchenOrderItem
            {
                ProductId = i.ProductId,
                Qty = i.Quantity,
                Notes = i.ItemNote,
                Status = KitchenOrderStatus.Pending
            }).ToList()
        };

        _context.KitchenOrders.Add(order);
        await _context.SaveChangesAsync();
        return order;
    }

    public async Task CompleteForSaleAsync(SaleInvoice invoice, int? priorKitchenOrderId = null)
    {
        if (!await IsKitchenEnabledAsync(invoice.BranchId))
            return;

        var linked = new List<KitchenOrder>();

        if (priorKitchenOrderId is > 0)
        {
            var prior = await _context.KitchenOrders
                .Include(o => o.Items)
                .FirstOrDefaultAsync(o =>
                    o.Id == priorKitchenOrderId.Value &&
                    o.BusinessId == invoice.BusinessId &&
                    o.BranchId == invoice.BranchId);
            if (prior != null)
                linked.Add(prior);
        }

        if (invoice.TableOrderId is > 0)
        {
            var byTable = await _context.KitchenOrders
                .Include(o => o.Items)
                .Where(o =>
                    o.TableOrderId == invoice.TableOrderId &&
                    o.BusinessId == invoice.BusinessId &&
                    o.BranchId == invoice.BranchId)
                .ToListAsync();
            linked.AddRange(byTable);
        }

        var bySale = await _context.KitchenOrders
            .Include(o => o.Items)
            .Where(o =>
                o.OrderId == invoice.Id &&
                o.BusinessId == invoice.BusinessId &&
                o.BranchId == invoice.BranchId)
            .ToListAsync();
        linked.AddRange(bySale);

        var distinct = linked
            .GroupBy(o => o.Id)
            .Select(g => g.First())
            .ToList();

        if (distinct.Count > 0)
        {
            // Counter orders (no table) are paid first and cooked after: keep them on the kitchen screen
            // unless the business turned that off.
            var keepOpen = invoice.TableOrderId is not > 0 &&
                await _moduleSettings.GetBool(
                    ModuleSettingKeys.Restaurant,
                    ModuleSettingKeys.RestaurantSettings.CounterOrderStaysInKitchen,
                    invoice.BranchId);

            foreach (var ticket in distinct)
            {
                ticket.OrderId = invoice.Id;
                if (invoice.TableOrderId is > 0)
                    ticket.TableOrderId ??= invoice.TableOrderId;
                if (keepOpen)
                    continue;
                ticket.Status = KitchenOrderStatus.Ready;
                foreach (var item in ticket.Items)
                    item.Status = KitchenOrderStatus.Ready;
            }

            await _context.SaveChangesAsync();
            return;
        }

        // No prior ticket — create a Ready ticket for kitchen items (paid without prior fire).
        var productIds = invoice.Items.Where(i => !i.IsDeleted).Select(i => i.ProductId).Distinct().ToList();
        if (productIds.Count == 0)
            return;

        var kitchenProductIds = await _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.IsKitchenItem == true)
            .Select(p => p.Id)
            .ToListAsync();

        var kitchenItems = invoice.Items
            .Where(i => !i.IsDeleted && kitchenProductIds.Contains(i.ProductId))
            .ToList();

        if (kitchenItems.Count == 0)
            return;

        var settledTicket = new KitchenOrder
        {
            OrderId = invoice.Id,
            TableOrderId = invoice.TableOrderId,
            TicketNo = BuildTicketNo(),
            Status = KitchenOrderStatus.Ready,
            CreatedAt = DateTime.UtcNow,
            BusinessId = invoice.BusinessId,
            BranchId = invoice.BranchId,
            Items = kitchenItems.Select(i => new KitchenOrderItem
            {
                ProductId = i.ProductId,
                Qty = i.Quantity,
                Notes = i.ItemNote,
                Status = KitchenOrderStatus.Ready
            }).ToList()
        };

        _context.KitchenOrders.Add(settledTicket);
        await _context.SaveChangesAsync();
    }

    public async Task<KitchenOrder?> CreateFromTableItemsAsync(
        int tableOrderId,
        int businessId,
        int branchId,
        IReadOnlyList<(int ProductId, decimal Qty, string? Notes)> items)
        => await CreateKitchenTicketAsync(businessId, branchId, tableOrderId, items);

    public Task<KitchenOrder?> CreateFromPosItemsAsync(
        int businessId,
        int branchId,
        IReadOnlyList<(int ProductId, decimal Qty, string? Notes)> items)
        => CreateKitchenTicketAsync(businessId, branchId, tableOrderId: null, items);

    private async Task<KitchenOrder?> CreateKitchenTicketAsync(
        int businessId,
        int branchId,
        int? tableOrderId,
        IReadOnlyList<(int ProductId, decimal Qty, string? Notes)> items)
    {
        if (!await IsKitchenEnabledAsync(branchId))
            return null;

        if (items == null || items.Count == 0)
            return null;

        var productIds = items.Select(i => i.ProductId).Distinct().ToList();
        var kitchenProductIds = (await _context.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id) && p.IsKitchenItem == true)
            .Select(p => p.Id)
            .ToListAsync()).ToHashSet();

        var kitchenLines = items.Where(i => kitchenProductIds.Contains(i.ProductId) && i.Qty > 0).ToList();
        if (kitchenLines.Count == 0)
            return null;

        var order = new KitchenOrder
        {
            TableOrderId = tableOrderId,
            TicketNo = BuildTicketNo(),
            Status = KitchenOrderStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            BusinessId = businessId,
            BranchId = branchId,
            Items = kitchenLines.Select(i => new KitchenOrderItem
            {
                ProductId = i.ProductId,
                Qty = i.Qty,
                Notes = i.Notes,
                Status = KitchenOrderStatus.Pending
            }).ToList()
        };

        _context.KitchenOrders.Add(order);
        await _context.SaveChangesAsync();
        return order;
    }

    public async Task<IReadOnlyList<KitchenSectionDto>> GetSectionsAsync(int businessId, int branchId)
    {
        return await _context.KitchenSections
            .AsNoTracking()
            .Where(s => s.BusinessId == businessId && s.BranchId == branchId && s.IsActive)
            .OrderBy(s => s.DisplayOrder)
            .ThenBy(s => s.Name)
            .Select(s => new KitchenSectionDto
            {
                Id = s.Id,
                Name = s.Name,
                DisplayOrder = s.DisplayOrder
            })
            .ToListAsync();
    }

    public async Task<KitchenBoardDto> GetBoardAsync(int businessId, int branchId)
    {
        var enabled = await IsKitchenEnabledAsync(branchId);
        var kotPrint = await IsKotPrintEnabledAsync(branchId);
        if (!enabled)
            return new KitchenBoardDto { Enabled = false, KotPrintEnabled = kotPrint };

        var orders = await _context.KitchenOrders
            .AsNoTracking()
            .Include(o => o.TableOrder).ThenInclude(t => t!.Table)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p!.KitchenSection)
            .Where(o =>
                o.BusinessId == businessId &&
                o.BranchId == branchId &&
                o.Status != KitchenOrderStatus.Ready)
            .OrderBy(o => o.CreatedAt)
            .ToListAsync();

        var boardItems = orders
            .SelectMany(o => o.Items
                .Where(i => i.Status != KitchenOrderStatus.Ready)
                .Select(i => new KitchenBoardItemDto
                {
                    ItemId = i.Id,
                    KitchenOrderId = o.Id,
                    SaleInvoiceId = o.OrderId,
                    TableOrderId = o.TableOrderId,
                    TableName = o.TableOrder?.Table?.Name,
                    TicketNo = string.IsNullOrWhiteSpace(o.TicketNo) ? $"K-{o.Id}" : o.TicketNo,
                    ProductId = i.ProductId,
                    ProductName = i.Product?.ProductName ?? $"Product #{i.ProductId}",
                    Qty = i.Qty,
                    Notes = i.Notes,
                    Status = i.Status.ToString(),
                    OrderStatus = o.Status.ToString(),
                    CreatedAt = o.CreatedAt,
                    KitchenSectionId = i.Product?.KitchenSectionId,
                    KitchenSection = i.Product?.KitchenSection?.Name ?? "General"
                }))
            .ToList();

        var stations = boardItems
            .GroupBy(i => new { i.KitchenSection, i.KitchenSectionId })
            .OrderBy(g => g.Key.KitchenSection)
            .Select(g => new KitchenStationDto
            {
                KitchenStation = g.Key.KitchenSection,
                KitchenSectionId = g.Key.KitchenSectionId,
                Items = g.OrderBy(i => i.CreatedAt).ToList()
            })
            .ToList();

        return new KitchenBoardDto
        {
            Enabled = true,
            KotPrintEnabled = kotPrint,
            Stations = stations
        };
    }

    public async Task<KitchenBoardItemDto?> UpdateItemStatusAsync(
        int itemId, KitchenOrderStatus status, int businessId, int branchId)
    {
        if (!await IsKitchenEnabledAsync(branchId))
            throw new InvalidOperationException("Kitchen Order is disabled.");

        var item = await _context.KitchenOrderItems
            .Include(i => i.KitchenOrder).ThenInclude(o => o.TableOrder).ThenInclude(t => t!.Table)
            .Include(i => i.Product)
                .ThenInclude(p => p.KitchenSection)
            .FirstOrDefaultAsync(i =>
                i.Id == itemId &&
                i.KitchenOrder.BusinessId == businessId &&
                i.KitchenOrder.BranchId == branchId)
            ?? throw new InvalidOperationException("Kitchen item not found.");

        item.Status = status;
        RecalcOrderStatus(item.KitchenOrder);
        await _context.SaveChangesAsync();

        return new KitchenBoardItemDto
        {
            ItemId = item.Id,
            KitchenOrderId = item.KitchenOrderId,
            SaleInvoiceId = item.KitchenOrder.OrderId,
            TableOrderId = item.KitchenOrder.TableOrderId,
            TableName = item.KitchenOrder.TableOrder?.Table?.Name,
            TicketNo = string.IsNullOrWhiteSpace(item.KitchenOrder.TicketNo)
                ? $"K-{item.KitchenOrderId}"
                : item.KitchenOrder.TicketNo,
            ProductId = item.ProductId,
            ProductName = item.Product?.ProductName ?? $"Product #{item.ProductId}",
            Qty = item.Qty,
            Notes = item.Notes,
            Status = item.Status.ToString(),
            OrderStatus = item.KitchenOrder.Status.ToString(),
            CreatedAt = item.KitchenOrder.CreatedAt,
            KitchenSectionId = item.Product?.KitchenSectionId,
            KitchenSection = item.Product?.KitchenSection?.Name ?? "General"
        };
    }

    public async Task UpdateOrderStatusAsync(
        int kitchenOrderId, KitchenOrderStatus status, int businessId, int branchId)
    {
        if (!await IsKitchenEnabledAsync(branchId))
            throw new InvalidOperationException("Kitchen Order is disabled.");

        var order = await _context.KitchenOrders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o =>
                o.Id == kitchenOrderId && o.BusinessId == businessId && o.BranchId == branchId)
            ?? throw new InvalidOperationException("Kitchen order not found.");

        order.Status = status;
        foreach (var item in order.Items)
            item.Status = status;

        await _context.SaveChangesAsync();
    }

    public async Task<KitchenKotDto?> GetKotAsync(int kitchenOrderId, int businessId, int branchId)
    {
        var order = await _context.KitchenOrders
            .AsNoTracking()
            .Include(o => o.Order)
            .Include(o => o.TableOrder!).ThenInclude(t => t.Table)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p!.KitchenSection)
            .FirstOrDefaultAsync(o =>
                o.Id == kitchenOrderId && o.BusinessId == businessId && o.BranchId == branchId);

        return order == null ? null : MapKot(order);
    }

    public async Task<KitchenKotDto?> GetKotBySaleAsync(int saleInvoiceId, int businessId, int branchId)
    {
        var order = await _context.KitchenOrders
            .AsNoTracking()
            .Include(o => o.Order)
            .Include(o => o.TableOrder!).ThenInclude(t => t.Table)
            .Include(o => o.Items)
                .ThenInclude(i => i.Product)
                    .ThenInclude(p => p!.KitchenSection)
            .Where(o =>
                o.OrderId == saleInvoiceId &&
                o.BusinessId == businessId &&
                o.BranchId == branchId)
            .OrderByDescending(o => o.Id)
            .FirstOrDefaultAsync();

        return order == null ? null : MapKot(order);
    }

    private static KitchenKotDto MapKot(KitchenOrder order)
    {
        var sections = order.Items
            .GroupBy(i => i.Product?.KitchenSection?.Name ?? "General")
            .OrderBy(g => g.Key)
            .Select(g => new KitchenKotSectionDto
            {
                SectionName = g.Key,
                Lines = g.Select(i => new KitchenKotLineDto
                {
                    ProductName = i.Product?.ProductName ?? $"Product #{i.ProductId}",
                    Qty = i.Qty,
                    Notes = i.Notes
                }).ToList()
            })
            .ToList();

        return new KitchenKotDto
        {
            KitchenOrderId = order.Id,
            TicketNo = string.IsNullOrWhiteSpace(order.TicketNo) ? $"K-{order.Id}" : order.TicketNo,
            CreatedAt = order.CreatedAt,
            InvoiceNo = order.Order?.InvoiceNo,
            TableName = order.TableOrder?.Table != null
                ? (string.IsNullOrWhiteSpace(order.TableOrder.Table.Name)
                    ? $"T-{order.TableOrder.Table.TableNumber:D2}"
                    : order.TableOrder.Table.Name)
                : null,
            WaiterName = string.IsNullOrWhiteSpace(order.TableOrder?.WaiterName) ? null : order.TableOrder!.WaiterName,
            Sections = sections
        };
    }

    private static void RecalcOrderStatus(KitchenOrder order)
    {
        if (order.Items.Count == 0)
        {
            order.Status = KitchenOrderStatus.Pending;
            return;
        }

        if (order.Items.All(i => i.Status == KitchenOrderStatus.Ready))
            order.Status = KitchenOrderStatus.Ready;
        else if (order.Items.Any(i => i.Status == KitchenOrderStatus.Preparing || i.Status == KitchenOrderStatus.Ready))
            order.Status = KitchenOrderStatus.Preparing;
        else
            order.Status = KitchenOrderStatus.Pending;
    }

    private static string BuildTicketNo() =>
        $"KOT-{DateTime.UtcNow:HHmmss}-{Random.Shared.Next(100, 999)}";
}
