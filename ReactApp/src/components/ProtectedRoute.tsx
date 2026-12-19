import React, { useEffect, useState } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'
import { usePermissionStore } from '../stores/usePermissionStore'
import { isBranchSelectionReady, type PermissionAction } from '../types/permissions'
import { FEATURE_KEYS, MODULE_RESTAURANT_SETTING_MAP } from '../types/featurePermissions'
import { usePosModuleMode } from '../hooks/usePosModuleMode'
import { useStockTrackingSettings } from '../hooks/useUnitVariantSettings'
import { authService } from '../services/authService'
import { authStorage } from '../utils/storage'

interface ProtectedRouteProps {
  children: React.ReactNode
  requireBranch?: boolean
  module?: string
  feature?: string
  action?: PermissionAction
}

const ProtectedRoute: React.FC<ProtectedRouteProps> = ({
  children,
  requireBranch = true,
  module,
  feature,
  action = 'view',
}) => {
  const { isAuthenticated, isHydrated, selectedBranchId } = useAuth()
  const location = useLocation()
  const hasModulePermission = usePermissionStore(
    (state) => !module || state.can(module, action),
  )
  // Where to send a user who may not open this page: the dashboard if they have it, otherwise the first
  // screen they are allowed to use (so a POS-only user lands on POS, not on an error page).
  const fallbackPath = usePermissionStore((state) =>
    state.can('Dashboard', 'view')
      ? '/'
      : state.can('POS Billing', 'view')
        ? '/pos'
        : state.can('Orders', 'view')
          ? '/orders'
          : '/',
  )
  const roleHasFeature = usePermissionStore((state) => !feature || state.hasFeature(feature))
  const { stockFeatureEnabled, loading: stockSettingsLoading } = useStockTrackingSettings(
    selectedBranchId && selectedBranchId > 0 ? selectedBranchId : undefined,
  )

  // Tables / Kitchen screens exist only when switched on in Module Settings (also blocks typed URLs).
  const restaurantScreen = module ? MODULE_RESTAURANT_SETTING_MAP[module] : undefined
  const posMode = usePosModuleMode(selectedBranchId && selectedBranchId > 0 ? selectedBranchId : undefined)
  const restaurantAllowed = !restaurantScreen
    ? true
    : restaurantScreen === 'tables'
      ? posMode.enableTableManagement
      : posMode.enableKitchenOrder

  // The permission list is read at login. When a page is denied, ask the server once for the current list
  // before sending the user away, so rights granted after login (or a stale session) work without re-login.
  const [recheckedKey, setRecheckedKey] = useState<string | null>(null)
  const [rechecking, setRechecking] = useState(false)
  const recheckKey = `${module ?? ''}|${action}`
  const needsRecheck = isHydrated && isAuthenticated && !hasModulePermission && recheckedKey !== recheckKey

  useEffect(() => {
    if (!needsRecheck) return
    let cancelled = false
    setRechecking(true)
    const run = async () => {
      try {
        const snapshot = authStorage.getSnapshot()
        const fresh = await authService.getPermissions()
        if (snapshot.token && snapshot.user) {
          authStorage.saveSession({
            user: snapshot.user,
            token: snapshot.token,
            branches: snapshot.branches,
            selectedBranchId: snapshot.selectedBranchId,
            permissions: fresh.permissions,
            features: fresh.features,
          })
          usePermissionStore.getState().setPermissions(fresh.permissions, snapshot.user.roleName ?? null, fresh.features)
        }
      } catch {
        // Keep the cached list when the refresh fails.
      } finally {
        if (!cancelled) {
          setRecheckedKey(recheckKey)
          setRechecking(false)
        }
      }
    }
    void run()
    return () => {
      cancelled = true
    }
  }, [needsRecheck, recheckKey])

  if (!isHydrated) {
    return (
      <div className="flex min-h-screen items-center justify-center bg-gray-50">
        <div className="rounded-lg bg-white px-6 py-4 shadow-sm">
          <p className="text-sm text-gray-600">Loading session...</p>
        </div>
      </div>
    )
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />
  }

  if (requireBranch && !isBranchSelectionReady(selectedBranchId)) {
    return <Navigate to="/select-branch" replace state={{ from: location.pathname }} />
  }

  const isStockFeature = feature === FEATURE_KEYS.STOCK

  // Wait for module settings — treating "still loading" as denied sent every
  // stock route click back to the dashboard.
  if (isStockFeature && stockSettingsLoading) {
    return (
      <div className="flex min-h-[40vh] items-center justify-center">
        <p className="text-sm text-gray-600">Loading...</p>
      </div>
    )
  }

  if (restaurantScreen && posMode.loading) {
    return (
      <div className="flex min-h-[40vh] items-center justify-center">
        <p className="text-sm text-gray-600">Loading...</p>
      </div>
    )
  }

  const hasFeatureAccess = isStockFeature ? stockFeatureEnabled : roleHasFeature

  if (!hasModulePermission && (needsRecheck || rechecking)) {
    return (
      <div className="flex min-h-[40vh] items-center justify-center">
        <p className="text-sm text-gray-600">Loading...</p>
      </div>
    )
  }

  if (!hasModulePermission || !hasFeatureAccess || !restaurantAllowed) {
    if (fallbackPath === location.pathname) {
      return (
        <div className="flex min-h-[40vh] items-center justify-center px-4">
          <p className="text-center text-sm text-gray-600">You do not have access to any page. Please contact your administrator.</p>
        </div>
      )
    }
    return <Navigate to={fallbackPath} replace />
  }

  return <>{children}</>
}

export default ProtectedRoute
