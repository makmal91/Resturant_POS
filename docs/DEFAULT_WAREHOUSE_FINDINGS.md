# Default warehouse: findings (notes only, nothing changed yet)

## Short answer

There is **no default warehouse** in this system. The "Default warehouse" text is only a label.
Whichever warehouse sorts first by name is used, so the "default" changes silently when a warehouse is added or renamed.

## What the code does today

### Data model
- `Domain/Warehouse.cs` has `Name`, `Code`, `Address`, `IsActive` only. There is no `IsDefault` column.
- `PosRegister` does have `IsDefault` (one default per branch, seeded in `PosRegisterDatabaseInitializer`). It is the pattern to copy.
- No seeder creates a warehouse. Warehouses exist only because a user creates them.

### Backend
- `WarehouseRepository.GetAllActiveAsync` returns active warehouses `OrderBy(w => w.Name)`. Nothing is ordered by default.
- `ProductService.ResolveOpeningStockWarehouseIdAsync` (line ~522): if the form sends warehouse `0`/null, it takes `activeWarehouses[0]`, the first by name.
  If there is no active warehouse it throws "At least one active warehouse is required to record opening stock."

### Frontend: screens that pick a warehouse
| Screen | File | Current behaviour |
|---|---|---|
| Product form, opening stock (2 places) | `modules/product/ProductForm.tsx` ~968, ~1004 | Fixed option "Default warehouse" with value 0. Backend then picks first by name. |
| POS billing | `modules/pos/POSBillingPage.tsx` ~350 and `modules/pos/hooks/usePOSBillingSetup.ts` ~33 | Selects `rows[0]` (first by name). |
| Restaurant POS | `modules/orders/RestaurantPOSPage.tsx` | Uses the `warehouseId` from setup, same first-by-name rule (to confirm). |
| Purchase form | `components/forms/PurchaseForm.tsx` ~686 | Selects `warehouses[0]` only when stock tracking is off. Otherwise shows "Select warehouse" and the user must choose. |
| Opening stock form | `components/forms/OpeningStockForm.tsx` ~883 | "Select warehouse", no default. |
| Stock adjustment form | `components/forms/StockAdjustmentForm.tsx` ~844 | "Select warehouse", no default. |
| Stock transfer form | `components/forms/StockTransferForm.tsx` | From/To warehouse, no default. |
| Reports and ledger | `StockReportPage`, `StockLedgerPage`, `StockByUnitPivotReportPage`, adjustment report | Warehouse filters. Need a check whether "all" or one is preselected. |
| Warehouse master | `modules/warehouse/WarehousePage.tsx`, `components/forms/WarehouseForm.tsx` | No default flag to show or edit. |

### Risks seen
1. The effective default is "first by name". Creating "ABC Store" after "AKH Warehouse" changes which warehouse POS and opening stock use, with no warning.
2. Different screens behave differently: some preselect, some force a choice.
3. Existing stock ledger rows already point at real warehouse ids, so a change must not touch them.

## Proposed design (for approval, not built)

1. Add `IsDefault` (bool) to `Warehouse`, one default per business + branch.
   Schema change goes in a startup patch (`*Initializer.cs`) like `PosRegisterDatabaseInitializer`, so it is idempotent and also covers existing databases.
2. On first creation of a warehouse in a branch, mark it default automatically.
   When the default is deactivated or deleted, block it or move the flag to another active warehouse.
3. Warehouse master gets a "Set as default" action and a "Default" badge. The user controls it.
4. Backend: add `GetDefaultAsync(businessId, branchId)`. `ResolveOpeningStockWarehouseIdAsync` and any other "pick first" logic use it, falling back to first active only if no default exists.
5. Frontend: one shared hook (for example `useDefaultWarehouse(branchId)`) used by every screen above, so the default is preselected and the user can still change it.
   Keep `warehouseService.getAllActive` sort order, but put the default first.
6. Backfill existing branches: mark the oldest active warehouse (lowest Id) as default so current behaviour for existing data is not surprising. Show the list to the user first.

## Open questions
- One default per **branch** or per business? (Warehouses are branch-scoped today, so per branch is the natural fit.)
- Should the Purchase / Opening stock / Adjustment forms preselect the default, or keep forcing a choice?
- For stock transfer, preselect the default as "From" only?
- Should reports preselect the default or show "All"?
