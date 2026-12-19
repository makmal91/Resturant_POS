# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

AKHSOFT POS: a multi-business, multi-branch POS/ERP (retail, restaurant, and pharmacy modes). ASP.NET Core 8 API + EF Core 8 on SQL Server, with a React 18 + Vite + Tailwind + Zustand frontend in `ReactApp/`.

## Commands

```powershell
# Backend (from repo root)
dotnet build POSSystem.sln
dotnet run --project API --launch-profile http   # http://localhost:5226, Swagger at /swagger in Development

# Frontend (from ReactApp/)
npm install
npm run dev                                      # http://localhost:5173
npm run build

# EF migrations (from repo root)
dotnet ef migrations add <Name> --project Infrastructure --startup-project API
dotnet ef migrations script --project Infrastructure --startup-project API --output Infrastructure/MigrationScripts/<Name>.sql

# Dev license: writes dev keys to API/appsettings.Development.json and creates API/licenses/system.lic
cd Tools\LicenseGenerator; dotnet run -- init-dev
```

- **There are no automated tests**, backend or frontend.
- **`npm run lint` is broken**: the script passes `--ext`, which the flat `eslint.config.js` rejects, and that config imports `typescript-eslint`, which is not installed.
- **`npm run build` does not type-check** (it is `vite build` only). Use `npx tsc --noEmit`, but it already reports over 200 errors, so compare against the baseline rather than expecting a clean run.
- `Tools/LicenseGenerator` (net9.0) is not in `POSSystem.sln`. The root `POSSystem.Domain/` folder is a stub; the real domain project is `Domain/`.

**Starting the API changes the database** named in `ConnectionStrings:DefaultConnection`. Depending on the `Database:*` flags in appsettings it creates the database, applies migrations, runs schema patches and seeds; it always runs a GL journal backfill and an opening-stock duplicate cleanup. Flags can also be forced on from the CLI, e.g. `dotnet run --project API -- --seed-database` (also `--create-database`, `--apply-migrations`, `--apply-schema-patches`).

## Backend architecture

Layers: `API` (controllers, middleware) → `Application` (services, DTOs, all interfaces, one folder per feature) → `Infrastructure` (EF Core, repositories) → `Domain` (entities). Keep the Controller → Service → Repository flow. Some feature services (kitchen, tables, medical, recipes, module settings, code generation) are implemented directly in `Infrastructure/Services`. DI is registered by hand in `Application/ServiceRegistration.cs` and `Infrastructure/ServiceRegistration.cs`.

### Request pipeline

Order matters in `API/Program.cs`: exception handling → request logging → CORS → authentication → `LicenseGate` (403s everything if the license is invalid) → `LicenseEnforcement` (business/branch/user creation limits) → `BranchAccess` → `PermissionAuthorization`. A shim prepends `/api` to paths lacking it, because IIS strips the prefix when hosting the API as a sub-application.

### Tenancy

- Entities derive from `BaseEntity` (`BusinessId`, `BranchId`, audit columns, `IsDeleted`). `POSDbContext.SaveChanges*` fills in missing tenant ids, sets audit fields, and turns deletes into soft deletes.
- **Do not rely on the global query filter for tenant isolation.** `BuildTenantFilter` embeds the tenant values as constants, and EF caches the model from the first context created (at startup, with no HTTP user), so in practice the filter only excludes soft-deleted rows. Repositories must filter by `BusinessId`/`BranchId` explicitly.
- In controllers, get ids from `this.ResolveBusinessId()` / `this.ResolveBranchId()`. The `X-Branch-Id` header is the active branch and outranks the JWT claim (the login-time default); `0` means "All Branches" and is only allowed for System Admin and Super Admin.

### Permissions

- `API/Authorization/ApiPermissionMapper.cs` maps the URL segment after `/api/` to a module, and the HTTP verb to an action. **An unmapped controller gets no permission check**, so a new controller needs an entry there or a `[RequirePermission(module, action)]` attribute.
- Module names live in `PermissionModules`; aliases are handled by `PermissionModuleResolver`.
- Only System Admin bypasses permissions. Super Admin has access to every branch but is still limited to its assigned permissions (`Domain/RoleNames.cs`).

### Database schema

Schema changes come from two places, both applied at startup: EF migrations, and idempotent SQL patches in `Infrastructure/Data/*Initializer.cs`, run in the order listed in `DatabaseBootstrapper.ApplySchemaPatchesAsync`. Check both when tracing a column. A failing patch or migration is logged but does not stop startup, so check the logs after schema work.

### Stock and accounting

- Stock on hand is derived from `StockLedger` rows. Cancelling or editing a document adds reversal rows.
- `GlTransaction` is the source of truth for financial reports. Journals are balanced lines sharing a `GroupId`; only `IsActive` rows count towards balances. Corrections reverse and repost rather than editing lines.
- Services post to the GL through `IAccountingIntegrationService` (`PostSaleAsync`, `PostPurchaseAsync`, `ReverseTransactionAsync`, ...). Any new financial document should do the same.
- Retry-on-failure is enabled for SQL Server, so explicit transactions need an execution strategy. Use the existing `RunInTransactionAsync` / `RunInSerializableTransactionAsync` repository helpers.

### Module settings

Restaurant, medical, recipe, multi-unit, variant and stock-tracking behaviour is switched by database settings (`ModuleSettingKeys`, `IModuleSettingService`). On the frontend, read them with `useModuleSettings` / `usePosModuleMode`. Code touching sales or stock must handle stock tracking being off.

## Frontend architecture

- Feature pages and their API services live in `src/modules/<feature>/`; shared forms in `src/components/forms/`.
- **Adding a page takes three steps**: register it in `src/routeRegistry.ts` (with `module`, and `feature` if gated), add a menu entry in `Infrastructure/Data/NavigationMenuSeeder.cs` (the sidebar tree comes from the API, not the route registry), and make sure the permission module exists. Fullscreen pages (`/pos`, `/orders`) are routed directly in `App.tsx`.
- All HTTP calls go through `src/services/api.ts`, which adds the auth token, `X-Business-Id`, `X-Branch-Id` and the `x-module`/`x-form`/`x-action` headers.
- `.env.development` points the dev frontend straight at `http://127.0.0.1:5226/api`, so the Vite proxy is not used by default.
- Branch selection: use `services/branchContext.ts` and the branch hooks. `getCurrentBranchId()` returns `null` in All Branches mode, where branch-scoped writes must be disabled.

## Project rules (from `.cursor/rules`)

- Reuse existing components and patterns; do not introduce parallel ones.
- Listing pages must use the existing `DataTable` component with server-side pagination, sorting and global search (`useServerSideTable` provides the state).
- Always use the existing `Sidebar`; never create another.
- Use the existing permission system for page access, Add/Edit/Delete/View buttons and table actions (`useModuleCrudAccess`, `usePermission`, `PermissionGate`, `ProtectedRoute`).
- Keep the existing Tailwind responsive structure working on mobile, tablet and desktop (see "Mandatory responsive design" below).
- List APIs must support paging, search and sorting. The rules file specifies `sortField`/`sortOrder` and a `{ data, total }` response, but the shared code uses `sortBy`/`sortDirection` (`PagedListQueryDto`) and returns `totalRecords`, `totalPages`, `currentPage` plus the rows, sometimes under an entity-named key such as `brands`. Match the neighbouring endpoints and `modules/shared/pagedList.ts`.

## Mandatory responsive design

Every frontend change must be fully responsive on all devices, however small the change. Never ship a desktop-only UI, and never assume a component is responsive without checking.

- **Devices:** desktop (1920, 1440, 1366px), laptop (1024-1366px), tablet (768-1024px), mobile (320-767px), including small and large phones.
- **Approach:** mobile-first, using the Tailwind breakpoints (`sm:`, `md:`, `lg:`, `xl:`, `2xl:`).
- **Layout:** no horizontal scrolling or content overflow. Buttons, inputs, forms, dropdowns and modals must fit mobile screens. Tables need a mobile layout or a horizontal scroll container. Dashboards, sidebars, navigation, cards and grids must adapt to small screens. Charts and graphs must resize.
- **Usability:** keep spacing, alignment, typography and readability sound on every device, and make touch targets comfortable.
- **Existing code:** never break the desktop layout while improving mobile. When modifying an existing component, preserve and improve its responsiveness.
- **Before calling a frontend task done:** check the desktop, tablet and mobile layouts, confirm there is no unintended horizontal overflow, verify interactions work with touch and mouse, and fix any responsive issues you introduced.

## Further docs

- `SETUP_REMINDER.md`: local setup, seeding, default login, troubleshooting
- `PRODUCTION_RELEASE_REMINDER.md`: release build and deployment
- `docs/LICENSE_DEPLOYMENT.md`: licensing, and which license files and keys must stay out of Git
