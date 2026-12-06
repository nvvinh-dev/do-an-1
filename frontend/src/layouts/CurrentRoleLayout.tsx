import { lazy, Suspense } from 'react'
import PageLoadingFallback from '@/components/PageLoadingFallback'
import { useCurrentUser } from '@/hooks/useCurrentUser'

// Tải lười như ở App.tsx, để S1, S2 chỉ tải layout của vai trò đang đăng nhập.
const AdminLayout = lazy(() => import('@/layouts/AdminLayout'))
const LandlordLayout = lazy(() => import('@/layouts/LandlordLayout'))
const TenantLayout = lazy(() => import('@/layouts/TenantLayout'))

/**
 * S1 Tài khoản và S2 Thông báo hiện trong layout của vai trò đang đăng nhập
 * (docs/frontend-screens.md mục 1). Luôn nằm dưới ProtectedRoute nên đã có tài khoản.
 */
export default function CurrentRoleLayout() {
  const { data: user } = useCurrentUser()

  return <Suspense fallback={<PageLoadingFallback />}>{renderRoleLayout(user?.roles)}</Suspense>
}

function renderRoleLayout(roles: readonly string[] | undefined) {
  if (roles?.includes('Admin')) {
    return <AdminLayout />
  }
  if (roles?.includes('Landlord')) {
    return <LandlordLayout />
  }
  return <TenantLayout />
}
