import type { SidebarTreeItem } from '../services/menuService'
import { resolveIconKey } from './MenuIcon'

/**
 * Sidebar-only grouping of report screens, wherever their module sits in the database
 * (Reports, Finance, ...). Permissions and the module tree itself are not changed.
 */
const REPORT_GROUPS: { id: number; name: string; icon: string; routes: string[] }[] = [
  {
    id: -1,
    name: 'Accounts Reports',
    icon: 'cashflow',
    routes: [
      '/reports/profit-loss',
      '/reports/trial-balance',
      '/accounting/ledger',
      '/cashflow/ledger',
      '/cashflow/summary',
      '/cashflow/register-history',
    ],
  },
  {
    id: -2,
    name: 'Inventory Reports',
    icon: 'stock',
    routes: [
      '/reports/stock',
      '/reports/stock-by-unit',
      '/reports/batch-stock',
      '/reports/expiry',
      '/reports/fast-moving-medicines',
      '/reports/stock-adjustment',
    ],
  },
  {
    id: -3,
    name: 'Purchase Reports',
    icon: 'purchase',
    routes: ['/reports/purchases', '/reports/supplier-payable', '/reports/payable-aging', '/ledger/suppliers'],
  },
  {
    id: -4,
    name: 'Sales Reports',
    icon: 'sales',
    routes: [
      '/reports/sales',
      '/reports/product-wise-sales',
      '/reports/table-wise-sales',
      '/reports/kitchen-item-sales',
      '/reports/waiter-wise-sales',
      '/reports/customer-outstanding',
      '/reports/receivable-aging',
      '/ledger/customers',
    ],
  },
]

const REPORT_ROUTES = new Set(REPORT_GROUPS.flatMap((g) => g.routes))

/** True when the current page is this item or anywhere below it. */
export const containsRoute = (item: SidebarTreeItem, path: string): boolean =>
  item.route === path || item.children.some((child) => containsRoute(child, path))

export function groupReports(tree: SidebarTreeItem[]): SidebarTreeItem[] {
  // Without a Reports menu there is nowhere to move them to, so leave everything where it is.
  if (!tree.some((item) => item.name === 'Reports')) return tree

  const found = new Map<string, SidebarTreeItem>()
  tree.forEach((group) =>
    group.children.forEach((child) => {
      if (child.route && REPORT_ROUTES.has(child.route)) found.set(child.route, child)
    }),
  )

  const subGroups: SidebarTreeItem[] = REPORT_GROUPS.map((group, index) => ({
    id: group.id,
    name: group.name,
    route: null,
    icon: group.icon,
    moduleName: null,
    displayOrder: index,
    // A report whose icon code has no drawing gets the report icon instead of the plain lines.
    children: group.routes.flatMap((route) => {
      const item = found.get(route)
      if (!item) return []
      return resolveIconKey(item.icon, item.name) === 'default' ? { ...item, icon: 'reports' } : item
    }),
  })).filter((group) => group.children.length > 0)

  return tree
    .map((item) => {
      const kept = item.children.filter((child) => !child.route || !REPORT_ROUTES.has(child.route))
      if (item.name === 'Reports') return { ...item, children: [...subGroups, ...kept] }
      return kept.length === item.children.length ? item : { ...item, children: kept }
    })
    .filter((item) => item.route || item.children.length > 0)
}
