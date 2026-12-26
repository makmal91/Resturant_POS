using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POSSystem.Application.Common.Constants;
using POSSystem.Domain;

namespace POSSystem.Infrastructure.Data;

public static class RolePermissionSeeder
{
    public static async Task SeedDefaultPermissionsAsync(POSDbContext context, ILogger logger)
    {
        var roles = await context.Roles
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .Select(r => new { r.Id, r.Name })
            .ToListAsync();

        foreach (var role in roles)
        {
            var existingPermissions = await context.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .ToListAsync();

            if (existingPermissions.Count == 0)
            {
                var permissions = BuildDefaultPermissions(role.Name);
                foreach (var permission in permissions)
                {
                    await context.RolePermissions.AddAsync(new RolePermission
                    {
                        RoleId = role.Id,
                        ModuleName = permission.ModuleName,
                        CanView = permission.CanView,
                        CanCreate = permission.CanCreate,
                        CanEdit = permission.CanEdit,
                        CanDelete = permission.CanDelete,
                        CanExport = permission.CanExport,
                        CanUpload = permission.CanUpload
                    });
                }
            }
            else
            {
                var defaults = BuildDefaultPermissions(role.Name)
                    .ToDictionary(p => p.ModuleName, StringComparer.OrdinalIgnoreCase);

                foreach (var module in PermissionModules.All)
                {
                    if (existingPermissions.Any(p => string.Equals(p.ModuleName, module, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    if (!defaults.TryGetValue(module, out var permission))
                        continue;

                    await context.RolePermissions.AddAsync(new RolePermission
                    {
                        RoleId = role.Id,
                        ModuleName = permission.ModuleName,
                        CanView = permission.CanView,
                        CanCreate = permission.CanCreate,
                        CanEdit = permission.CanEdit,
                        CanDelete = permission.CanDelete,
                        CanExport = permission.CanExport,
                        CanUpload = permission.CanUpload
                    });
                }
            }

            try
            {
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to seed permissions for role {RoleName}", role.Name);
            }
        }

        await EnsureSubModulePermissionsAsync(context, logger);
        await BackfillRolePermissionModuleIdsAsync(context, logger);
    }

    private static async Task BackfillRolePermissionModuleIdsAsync(POSDbContext context, ILogger logger)
    {
        try
        {
            var modules = await context.PermissionModules
                .AsNoTracking()
                .Where(m => !m.IsDeleted && m.ModuleKey != string.Empty)
                .Select(m => new { m.Id, m.ModuleKey, m.ModuleName })
                .ToListAsync();

            var byKey = modules.ToDictionary(m => m.ModuleKey, m => m.Id, StringComparer.OrdinalIgnoreCase);
            var byName = modules.ToDictionary(m => m.ModuleName, m => m.Id, StringComparer.OrdinalIgnoreCase);

            var permissions = await context.RolePermissions
                .IgnoreQueryFilters()
                .Where(rp => rp.ModuleId == null && !rp.IsDeleted)
                .ToListAsync();

            foreach (var permission in permissions)
            {
                if (byKey.TryGetValue(permission.ModuleName, out var moduleId) ||
                    byName.TryGetValue(permission.ModuleName, out moduleId))
                {
                    permission.ModuleId = moduleId;
                }
            }

            if (permissions.Count > 0)
                await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to backfill RolePermission ModuleId values after seed.");
        }
    }

    // Sub-screens that used to be visible just because their parent module was granted. They now need their
    // own permission, so roles that already had the parent get a matching row once (never overwritten later).
    private static readonly (string Child, string Parent)[] SubModuleParents =
    [
        ("POS Billing.Tables", PermissionModules.PosBilling),
        ("POS Billing.Kitchen", PermissionModules.PosBilling),
        ("CashFlow.Ledger", PermissionModules.CashFlow),
        ("CashFlow.Summary", PermissionModules.CashFlow),
        ("CashFlow.JournalVoucher", PermissionModules.CashFlow),
        ("StockReports.ByUnit", PermissionModules.StockReports),
        ("System Settings.Modules", PermissionModules.SystemSettings),
        ("PartyLedger.PaySupplier", PermissionModules.PartyLedger),
        ("PartyLedger.CustomerLedger", PermissionModules.PartyLedger),
        ("PartyLedger.SupplierLedger", PermissionModules.PartyLedger),
    ];

    private static async Task EnsureSubModulePermissionsAsync(POSDbContext context, ILogger logger)
    {
        try
        {
            var modules = await context.PermissionModules
                .AsNoTracking()
                .Where(m => !m.IsDeleted)
                .Select(m => new { m.Id, m.ModuleKey })
                .ToListAsync();
            var idByKey = modules.Where(m => !string.IsNullOrEmpty(m.ModuleKey))
                .GroupBy(m => m.ModuleKey, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

            var rows = await context.RolePermissions.IgnoreQueryFilters().Where(rp => !rp.IsDeleted).ToListAsync();

            foreach (var (child, parent) in SubModuleParents)
            {
                idByKey.TryGetValue(child, out var childId);
                foreach (var roleRows in rows.GroupBy(r => r.RoleId))
                {
                    var parentRow = roleRows.FirstOrDefault(r =>
                        string.Equals(r.ModuleName, parent, StringComparison.OrdinalIgnoreCase));
                    if (parentRow == null || !parentRow.CanView)
                        continue;

                    var hasChild = roleRows.Any(r =>
                        string.Equals(r.ModuleName, child, StringComparison.OrdinalIgnoreCase) ||
                        (childId != 0 && r.ModuleId == childId));
                    if (hasChild)
                        continue;

                    await context.RolePermissions.AddAsync(new RolePermission
                    {
                        RoleId = roleRows.Key,
                        ModuleId = childId == 0 ? null : childId,
                        ModuleName = child,
                        CanView = parentRow.CanView,
                        CanCreate = parentRow.CanCreate,
                        CanEdit = parentRow.CanEdit,
                        CanDelete = parentRow.CanDelete,
                        CanExport = parentRow.CanExport,
                        CanUpload = parentRow.CanUpload,
                        IsDeleted = false,
                        CreatedAt = DateTime.UtcNow
                    });
                }
            }

            await context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed to ensure sub-module permissions.");
        }
    }

    private static IReadOnlyList<(string ModuleName, bool CanView, bool CanCreate, bool CanEdit, bool CanDelete, bool CanExport, bool CanUpload)> BuildDefaultPermissions(string roleName)
    {
        if (string.Equals(roleName, RoleNames.SystemAdmin, StringComparison.OrdinalIgnoreCase))
        {
            return PermissionModules.All
                .Select(module => (module, true, true, true, true, true, true))
                .ToList();
        }

        if (string.Equals(roleName, RoleNames.SuperAdmin, StringComparison.OrdinalIgnoreCase))
        {
            // Super Admin permissions are assigned by System Admin; start with dashboard access only.
            return PermissionModules.All
                .Select(module => module switch
                {
                    PermissionModules.Dashboard => (module, true, false, false, false, false, false),
                    _ => (module, false, false, false, false, false, false)
                })
                .ToList();
        }

        if (string.Equals(roleName, RoleNames.Admin, StringComparison.OrdinalIgnoreCase))
        {
            // Admin can manage everything including Role permissions
            // (protected roles like SystemAdmin/SuperAdmin are restricted at the API layer)
            return PermissionModules.All
                .Select(module => (module, true, true, true, true, true, true))
                .ToList();
        }

        if (string.Equals(roleName, RoleNames.Manager, StringComparison.OrdinalIgnoreCase))
        {
            return PermissionModules.All
                .Select(module => module switch
                {
                    PermissionModules.Users or PermissionModules.Roles or PermissionModules.Businesses =>
                        (module, false, false, false, false, false, false),
                    PermissionModules.Reports or PermissionModules.Dashboard or
                    PermissionModules.SalesReports or PermissionModules.ProductWiseSalesReport or PermissionModules.PurchaseReports or
                    PermissionModules.StockReports or PermissionModules.CustomerOutstandingReport or
                    PermissionModules.SupplierPayableReport or PermissionModules.ProfitLossReport or
                    PermissionModules.CustomerReceivableAgingReport or PermissionModules.SupplierPayableAgingReport or
                    PermissionModules.TrialBalanceReport or
                    PermissionModules.TableWiseSalesReport or PermissionModules.KitchenItemSalesReport or
                    PermissionModules.WaiterWiseSalesReport or PermissionModules.ExpiryReport or
                    PermissionModules.BatchStockReport or PermissionModules.FastMovingMedicinesReport =>
                        (module, true, false, false, false, true, false),
                    PermissionModules.PosBilling or PermissionModules.AiAssistant =>
                        (module, true, false, false, false, false, false),
                    PermissionModules.Expenses or PermissionModules.CashFlow or PermissionModules.PartyLedger =>
                        (module, true, true, false, false, true, false),
                    _ => (module, true, true, true, false, true, true)
                })
                .ToList();
        }

        if (string.Equals(roleName, RoleNames.Cashier, StringComparison.OrdinalIgnoreCase))
        {
            return PermissionModules.All
                .Select(module =>
                {
                    if (string.Equals(module, PermissionModules.PosBilling, StringComparison.OrdinalIgnoreCase))
                        return (module, true, true, false, false, false, false);

                    if (string.Equals(module, PermissionModules.Orders, StringComparison.OrdinalIgnoreCase))
                        return (module, true, true, false, false, false, false);

                    return (module, false, false, false, false, false, false);
                })
                .ToList();
        }

        return PermissionModules.All
            .Select(module => (module, false, false, false, false, false, false))
            .ToList();
    }
}
