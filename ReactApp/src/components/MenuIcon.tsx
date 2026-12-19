import React from 'react'

// ---------------------------------------------------------------------------
// SVG Icon system — clean outline icons, shared by sidebar & dashboards
// ---------------------------------------------------------------------------

export const ICON_PATHS = {
  dashboard:      'M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-6 0a1 1 0 001-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 001 1m-6 0h6',
  pos:            'M9.75 17L9 20l-1 1h8l-1-1-.75-3M3 13h18M5 17h14a2 2 0 002-2V5a2 2 0 00-2-2H5a2 2 0 00-2 2v10a2 2 0 002 2z',
  products:       'M20 7l-8-4-8 4m16 0l-8 4m8-4v10l-8 4m0-10L4 7m8 4v10M4 7v10l8 4',
  categories:     'M7 7h.01M7 3h5c.512 0 1.024.195 1.414.586l7 7a2 2 0 010 2.828l-7 7a2 2 0 01-2.828 0l-7-7A1.994 1.994 0 013 12V7a4 4 0 014-4z',
  subcategories:  'M4 5a1 1 0 011-1h4a1 1 0 011 1v4a1 1 0 01-1 1H5a1 1 0 01-1-1V5zm10 0a1 1 0 011-1h4a1 1 0 011 1v4a1 1 0 01-1 1h-4a1 1 0 01-1-1V5zM4 15a1 1 0 011-1h4a1 1 0 011 1v4a1 1 0 01-1 1H5a1 1 0 01-1-1v-4zm10 0a1 1 0 011-1h4a1 1 0 011 1v4a1 1 0 01-1 1h-4a1 1 0 01-1-1v-4z',
  brands:         'M5 3v4M3 5h4M6 17v4m-2-2h4m5-16l2.286 6.857L21 12l-5.714 2.143L13 21l-2.286-6.857L5 12l5.714-2.143L13 3z',
  units:          'M7 7h10M7 12h10M7 17h4m4-14v18',
  users:          'M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z',
  customers:      'M17 20h5v-2a3 3 0 00-5.356-1.857M17 20H7m10 0v-2c0-.656-.126-1.283-.356-1.857M7 20H2v-2a3 3 0 015.356-1.857M7 20v-2c0-.656.126-1.283.356-1.857m0 0a5.002 5.002 0 019.288 0M15 7a3 3 0 11-6 0 3 3 0 016 0zm6 3a2 2 0 11-4 0 2 2 0 014 0zM7 10a2 2 0 11-4 0 2 2 0 014 0z',
  roles:          'M9 12l2 2 4-4m5.618-4.016A11.955 11.955 0 0112 2.944a11.955 11.955 0 01-8.618 3.04A12.02 12.02 0 003 9c0 5.591 3.824 10.29 9 11.622 5.176-1.332 9-6.03 9-11.622 0-1.042-.133-2.052-.382-3.016z',
  businesses:     'M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4',
  branches:       'M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0zM15 11a3 3 0 11-6 0 3 3 0 016 0z',
  warehouses:     'M8 14v3m4-3v3m4-3v3M3 21h18M3 10h18M3 7l9-4 9 4M4 10h16v11H4V10z',
  suppliers:      'M8 7h12m0 0l-4-4m4 4l-4 4m0 6H4m0 0l4 4m-4-4l4-4',
  purchase:       'M3 3h2l.4 2M7 13h10l4-8H5.4M7 13L5.4 5M7 13l-2.293 2.293c-.63.63-.184 1.707.707 1.707H17m0 0a2 2 0 100 4 2 2 0 000-4zm-8 2a2 2 0 11-4 0 2 2 0 014 0z',
  sales:          'M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2m-3 7h3m-3 4h3m-6-4h.01M9 16h.01',
  invoices:       'M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z',
  inventory:      'M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2m-6 9l2 2 4-4',
  stock:          'M16 8v8m-4-5v5m-4-2v2m-2 4h12a2 2 0 002-2V6a2 2 0 00-2-2H6a2 2 0 00-2 2v12a2 2 0 002 2z',
  reports:        'M9 17v-2m3 2v-4m3 4v-6m2 10H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z',
  orders:         'M9 5H7a2 2 0 00-2 2v12a2 2 0 002 2h10a2 2 0 002-2V7a2 2 0 00-2-2h-2M9 5a2 2 0 002 2h2a2 2 0 002-2M9 5a2 2 0 012-2h2a2 2 0 012 2m-6 4h.01M9 12h.01M9 16h.01M13 8h2m-2 4h2m-2 4h2',
  menu:           'M12 6V4m0 2a2 2 0 100 4m0-4a2 2 0 110 4m-6 8a2 2 0 100-4m0 4a2 2 0 110-4m0 4v2m0-6V4m6 6v10m6-2a2 2 0 100-4m0 4a2 2 0 110-4m0 4v2m0-6V4',
  expenses:       'M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z',
  cashflow:       'M7 12l3-3 3 3 4-4M8 21l4-4 4 4M3 4h18M4 4h16v12a1 1 0 01-1 1H5a1 1 0 01-1-1V4z',
  settings:       'M15 12a3 3 0 11-6 0 3 3 0 016 0z',
  codeseq:        'M7 20h14M4 16h16M4 12h16M4 8h16M4 4h16',
  countries:      'M3.055 11H5a2 2 0 012 2v1a2 2 0 002 2 2 2 0 012 2v2.945M8 3.935V5.5A2.5 2.5 0 0010.5 8h.5a2 2 0 012 2 2 2 0 104 0 2 2 0 012-2h1.064M15 20.488V18a2 2 0 012-2h3.064M21 12a9 9 0 11-18 0 9 9 0 0118 0z',
  cities:         'M15 11a3 3 0 11-6 0 3 3 0 016 0z',
  sizes:          'M19 11H5m14 0a2 2 0 012 2v6a2 2 0 01-2 2H5a2 2 0 01-2-2v-6a2 2 0 012-2m14 0V9a2 2 0 00-2-2M5 11V9a2 2 0 012-2m0 0V5a2 2 0 012-2h6a2 2 0 012 2v2M7 7h10',
  colors:         'M7 21a4 4 0 01-4-4V5a2 2 0 012-2h4a2 2 0 012 2v12a4 4 0 01-4 4zm0 0h12a2 2 0 002-2v-4a2 2 0 00-2-2h-2.343M11 7.343l1.657-1.657a2 2 0 012.828 0l2.829 2.829a2 2 0 010 2.828l-8.486 8.485M7 17h.01',
  expensecategories: 'M7 7h.01M7 3h5c.512 0 1.024.195 1.414.586l7 7a2 2 0 010 2.828l-7 7a2 2 0 01-2.828 0l-7-7A1.994 1.994 0 013 12V7a4 4 0 014-4z',
  alert:          'M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z',
  default:        'M4 6h16M4 12h16M4 18h7',
} as const

export type MenuIconKey = keyof typeof ICON_PATHS

/** Icons that need a secondary stroke path (e.g. cog ring). */
export const ICON_PATH_SETS: Partial<Record<MenuIconKey, string[]>> = {
  settings: [
    'M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z',
    ICON_PATHS.settings,
  ],
  cities: [
    'M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z',
    ICON_PATHS.cities,
  ],
}

/** Resolve an icon key from the DB icon string or module name */
export const resolveIconKey = (icon: string | null | undefined, name: string): MenuIconKey => {
  const candidates = [icon, name].filter(Boolean) as string[]

  for (const raw of candidates) {
    const key = raw.toLowerCase().replace(/[\s_-]+/g, '')
    const map: Record<string, MenuIconKey> = {
      d: 'dashboard',
      pos: 'pos',
      p: 'products',
      c: 'categories',
      sc: 'subcategories',
      bn: 'brands',
      un: 'units',
      u: 'users',
      cu: 'customers',
      r: 'roles',
      b: 'businesses',
      br: 'branches',
      w: 'warehouses',
      su: 'suppliers',
      pu: 'purchase',
      i: 'invoices',
      s: 'sales',
      st: 'stock',
      rp: 'reports',
      inv: 'inventory',
      o: 'orders',
      m: 'menu',
      dashboard: 'dashboard',
      posbilling: 'pos',
      products: 'products',
      categories: 'categories',
      businessmanagement: 'businesses',
      userrolemanagement: 'users',
      productmanagement: 'products',
      inventorymanagement: 'stock',
      purchasemanagement: 'purchase',
      salesmanagement: 'pos',
      finance: 'expenses',
      settings: 'settings',
      variants: 'products',
      stocktransfer: 'inventory',
      salesreports: 'reports',
      purchasereports: 'reports',
      stockreports: 'reports',
      systemsettings: 'settings',
      set: 'settings',
      codeseq: 'codeseq',
      cs: 'codeseq',
      codesequences: 'codeseq',
      rc: 'menu',
      recipes: 'menu',
      productsrecipes: 'menu',
      tbl: 'branches',
      tablemanagement: 'branches',
      posbillingtables: 'branches',
      kit: 'orders',
      kitchenscreen: 'orders',
      posbillingkitchen: 'orders',
      modset: 'settings',
      modulesettings: 'settings',
      systemsettingsmodules: 'settings',
      countries: 'countries',
      co: 'countries',
      cities: 'cities',
      ci: 'cities',
      sizes: 'sizes',
      sz: 'sizes',
      colors: 'colors',
      cl: 'colors',
      expensecategories: 'expensecategories',
      expensecategory: 'expensecategories',
      ec: 'expensecategories',
      invoices: 'invoices',
      rolespermissions: 'roles',
      subcategories: 'subcategories',
      brands: 'brands',
      units: 'units',
      users: 'users',
      customers: 'customers',
      roles: 'roles',
      businesses: 'businesses',
      branches: 'branches',
      warehouses: 'warehouses',
      suppliers: 'suppliers',
      purchase: 'purchase',
      sales: 'sales',
      invoicehistory: 'invoices',
      saleslist: 'sales',
      inventory: 'inventory',
      stock: 'stock',
      stockin: 'stock',
      stockout: 'stock',
      reports: 'reports',
      orders: 'orders',
      menu: 'menu',
      masterdata: 'products',
      operations: 'pos',
      accounts: 'cashflow',
      expenses: 'expenses',
      cashflow: 'cashflow',
      cashdashboard: 'cashflow',
      cashledger: 'cashflow',
      cashsummary: 'cashflow',
      exp: 'expenses',
      cf: 'cashflow',
      cfl: 'cashflow',
      cfs: 'cashflow',
    }
    if (map[key]) return map[key]
  }

  return 'default'
}

export interface MenuIconProps {
  icon?: string | null
  name?: string
  iconKey?: MenuIconKey
  className?: string
}

const MenuIcon: React.FC<MenuIconProps> = ({
  icon,
  name = '',
  iconKey,
  className = 'w-[18px] h-[18px]',
}) => {
  const key = iconKey ?? resolveIconKey(icon, name)
  const pathSet = ICON_PATH_SETS[key]
  const paths = pathSet ?? [ICON_PATHS[key] ?? ICON_PATHS.default]

  return (
    <svg
      className={`flex-shrink-0 ${className}`}
      fill="none"
      viewBox="0 0 24 24"
      stroke="currentColor"
      strokeWidth={1.6}
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden
    >
      {paths.map((d, index) => (
        <path key={index} d={d} />
      ))}
    </svg>
  )
}

export default MenuIcon
