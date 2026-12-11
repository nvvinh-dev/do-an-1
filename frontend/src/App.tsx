import type { ComponentType } from 'react'
import { createBrowserRouter, type RouteObject } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import PageLoadingFallback from '@/components/PageLoadingFallback'
import ProtectedRoute from '@/components/ProtectedRoute'
import RouteErrorFallback from '@/components/RouteErrorFallback'
import { Toaster } from '@/components/ui/sonner'
import AuthLayout from '@/layouts/AuthLayout'
import CurrentRoleLayout from '@/layouts/CurrentRoleLayout'
import PublicLayout from '@/layouts/PublicLayout'
import RootLayout from '@/layouts/RootLayout'
import ForgotPasswordPage from '@/pages/auth/ForgotPasswordPage'
import LoginPage from '@/pages/auth/LoginPage'
import RegisterPage from '@/pages/auth/RegisterPage'
import ResetPasswordPage from '@/pages/auth/ResetPasswordPage'
import NotFoundPage from '@/pages/public/NotFoundPage'
import RoomPublicDetailPage from '@/pages/public/RoomPublicDetailPage'
import SearchPage from '@/pages/public/SearchPage'

/**
 * Tải lười một layout hoặc trang qua `lazy` của React Router: file chỉ được tải khi người dùng mở route đó.
 * Nhóm công khai và xác thực import thẳng nên nằm trong chunk chính; ba nhóm `/tenant`, `/landlord`, `/admin`
 * cùng S1, S2, S3 tải lười, nên khách mở `/` không tải code của màn Người thuê, Chủ trọ và Admin.
 */
function lazyRoute(load: () => Promise<{ default: ComponentType }>): RouteObject['lazy'] {
  return async () => ({ Component: (await load()).default })
}

// Đường dẫn và file trang theo docs/frontend-screens.md mục 2–7; layout theo mục 1.
// Đường dẫn lạ trong nhóm của một vai trò vẫn qua kiểm tra vai trò trước khi tới NotFoundPage.
const routes: RouteObject[] = [
  // Khách và mọi vai trò
  {
    element: <PublicLayout />,
    // Lỗi ở chính khung (thanh trên) thì thay cả khung.
    errorElement: <RouteErrorFallback />,
    children: [
      {
        // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ thanh trên để sang trang khác.
        errorElement: <RouteErrorFallback />,
        children: [
          { path: '/', element: <SearchPage /> },
          { path: '/rooms/:id', element: <RoomPublicDetailPage /> },
          {
            // Bốn màn xác thực có ảnh bên cạnh form.
            element: <AuthLayout />,
            children: [
              { path: '/login', element: <LoginPage /> },
              { path: '/register', element: <RegisterPage /> },
              { path: '/forgot-password', element: <ForgotPasswordPage /> },
              { path: '/reset-password', element: <ResetPasswordPage /> },
            ],
          },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
    ],
  },

  // Dùng chung, hiện trong layout của vai trò đang đăng nhập
  {
    element: <ProtectedRoute />,
    // Lỗi ở chính khung của vai trò đang đăng nhập thì thay cả khung.
    errorElement: <RouteErrorFallback />,
    children: [
      {
        element: <CurrentRoleLayout />,
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { path: '/account', lazy: lazyRoute(() => import('@/pages/shared/AccountPage')) },
              // Admin không có màn Thông báo và Khiếu nại của tôi (docs/frontend-screens.md mục 1, 4, 8.4)
              {
                element: <ProtectedRoute roles={['Tenant', 'Landlord']} />,
                children: [
                  { path: '/notifications', lazy: lazyRoute(() => import('@/pages/shared/NotificationsPage')) },
                  { path: '/complaints', lazy: lazyRoute(() => import('@/pages/shared/ComplaintListPage')) },
                  { path: '/complaints/new', lazy: lazyRoute(() => import('@/pages/shared/CreateComplaintPage')) },
                  { path: '/complaints/:id', lazy: lazyRoute(() => import('@/pages/shared/ComplaintDetailPage')) },
                ],
              },
            ],
          },
        ],
      },
    ],
  },

  {
    path: '/tenant',
    element: <ProtectedRoute roles={['Tenant']} />,
    // Lỗi ở chính khung (thanh bên, chuông thông báo) thì thay cả khung.
    errorElement: <RouteErrorFallback />,
    children: [
      {
        lazy: lazyRoute(() => import('@/layouts/TenantLayout')),
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, lazy: lazyRoute(() => import('@/pages/tenant/TenantDashboardPage')) },
              { path: 'landlord-application', lazy: lazyRoute(() => import('@/pages/tenant/LandlordApplicationPage')) },
              { path: 'rental-requests', lazy: lazyRoute(() => import('@/pages/tenant/TenantRentalRequestListPage')) },
              { path: 'rental-requests/:id', lazy: lazyRoute(() => import('@/pages/tenant/TenantRentalRequestDetailPage')) },
              { path: 'contracts', lazy: lazyRoute(() => import('@/pages/tenant/TenantContractListPage')) },
              { path: 'contracts/:id', lazy: lazyRoute(() => import('@/pages/tenant/TenantContractDetailPage')) },
              { path: 'invoices', lazy: lazyRoute(() => import('@/pages/tenant/TenantInvoiceListPage')) },
              { path: 'invoices/:id', lazy: lazyRoute(() => import('@/pages/tenant/TenantInvoiceDetailPage')) },
              { path: 'payments/:code', lazy: lazyRoute(() => import('@/pages/tenant/PaymentResultPage')) },
              { path: 'maintenance-requests', lazy: lazyRoute(() => import('@/pages/tenant/TenantMaintenanceRequestListPage')) },
              { path: 'maintenance-requests/new', lazy: lazyRoute(() => import('@/pages/tenant/ReportMaintenanceRequestPage')) },
              { path: 'maintenance-requests/:id', lazy: lazyRoute(() => import('@/pages/tenant/TenantMaintenanceRequestDetailPage')) },
              { path: 'roommate', lazy: lazyRoute(() => import('@/pages/tenant/RoommateMatchesPage')) },
              { path: 'roommate/profile', lazy: lazyRoute(() => import('@/pages/tenant/RoommateProfilePage')) },
              { path: 'roommate/invitations', lazy: lazyRoute(() => import('@/pages/tenant/RoommateInvitationsPage')) },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },

  // T11 cổng thanh toán giả lập: chỉ Tenant như `/tenant/*`, nhưng không có `TenantLayout` vì trang đóng vai cổng
  // của bên thứ ba (docs/frontend-screens.md mục 1, 5).
  {
    path: '/mock-gateway',
    element: <ProtectedRoute roles={['Tenant']} />,
    errorElement: <RouteErrorFallback />,
    children: [
      { path: ':code', lazy: lazyRoute(() => import('@/pages/tenant/MockGatewayPage')) },
      { path: '*', element: <NotFoundPage /> },
    ],
  },

  {
    path: '/landlord',
    element: <ProtectedRoute roles={['Landlord']} />,
    // Lỗi ở chính khung (thanh bên, chuông thông báo) thì thay cả khung.
    errorElement: <RouteErrorFallback />,
    children: [
      {
        lazy: lazyRoute(() => import('@/layouts/LandlordLayout')),
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, lazy: lazyRoute(() => import('@/pages/landlord/LandlordDashboardPage')) },
              { path: 'properties', lazy: lazyRoute(() => import('@/pages/landlord/PropertyListPage')) },
              { path: 'properties/new', lazy: lazyRoute(() => import('@/pages/landlord/PropertyFormPage')) },
              { path: 'properties/:id', lazy: lazyRoute(() => import('@/pages/landlord/PropertyDetailPage')) },
              { path: 'properties/:id/edit', lazy: lazyRoute(() => import('@/pages/landlord/PropertyFormPage')) },
              { path: 'properties/:propertyId/rooms/new', lazy: lazyRoute(() => import('@/pages/landlord/RoomFormPage')) },
              { path: 'rooms/:id', lazy: lazyRoute(() => import('@/pages/landlord/LandlordRoomDetailPage')) },
              { path: 'rooms/:id/edit', lazy: lazyRoute(() => import('@/pages/landlord/RoomFormPage')) },
              { path: 'bank-account', lazy: lazyRoute(() => import('@/pages/landlord/BankAccountPage')) },
              { path: 'rental-requests', lazy: lazyRoute(() => import('@/pages/landlord/LandlordRentalRequestListPage')) },
              { path: 'rental-requests/:id', lazy: lazyRoute(() => import('@/pages/landlord/LandlordRentalRequestDetailPage')) },
              { path: 'contracts', lazy: lazyRoute(() => import('@/pages/landlord/LandlordContractListPage')) },
              { path: 'contracts/new', lazy: lazyRoute(() => import('@/pages/landlord/ContractFormPage')) },
              { path: 'contracts/:id', lazy: lazyRoute(() => import('@/pages/landlord/LandlordContractDetailPage')) },
              { path: 'contracts/:id/edit', lazy: lazyRoute(() => import('@/pages/landlord/ContractFormPage')) },
              { path: 'contracts/:id/invoices/new', lazy: lazyRoute(() => import('@/pages/landlord/InvoiceFormPage')) },
              { path: 'contracts/:id/settlement', lazy: lazyRoute(() => import('@/pages/landlord/SettlementPage')) },
              { path: 'invoices', lazy: lazyRoute(() => import('@/pages/landlord/LandlordInvoiceListPage')) },
              { path: 'invoices/billing', lazy: lazyRoute(() => import('@/pages/landlord/BillingPage')) },
              { path: 'invoices/:id', lazy: lazyRoute(() => import('@/pages/landlord/LandlordInvoiceDetailPage')) },
              { path: 'invoices/:id/edit', lazy: lazyRoute(() => import('@/pages/landlord/InvoiceFormPage')) },
              { path: 'maintenance-requests', lazy: lazyRoute(() => import('@/pages/landlord/LandlordMaintenanceRequestListPage')) },
              { path: 'maintenance-requests/:id', lazy: lazyRoute(() => import('@/pages/landlord/LandlordMaintenanceRequestDetailPage')) },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },

  {
    path: '/admin',
    element: <ProtectedRoute roles={['Admin']} />,
    // Lỗi ở chính khung (thanh bên) thì thay cả khung.
    errorElement: <RouteErrorFallback />,
    children: [
      {
        lazy: lazyRoute(() => import('@/layouts/AdminLayout')),
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, lazy: lazyRoute(() => import('@/pages/admin/AdminDashboardPage')) },
              { path: 'landlord-applications', lazy: lazyRoute(() => import('@/pages/admin/LandlordApplicationListPage')) },
              { path: 'landlord-applications/:id', lazy: lazyRoute(() => import('@/pages/admin/LandlordApplicationReviewPage')) },
              { path: 'complaints', lazy: lazyRoute(() => import('@/pages/admin/AdminComplaintListPage')) },
              { path: 'complaints/:id', lazy: lazyRoute(() => import('@/pages/admin/AdminComplaintDetailPage')) },
              { path: 'users', lazy: lazyRoute(() => import('@/pages/admin/UserListPage')) },
              { path: 'audit-logs', lazy: lazyRoute(() => import('@/pages/admin/AuditLogPage')) },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
]

// `RootLayout` bọc mọi route để gắn `ScrollRestoration` và thanh đang tải trang một lần cho cả ứng dụng.
// Mở thẳng URL của route tải lười (tải lại trang ở `/landlord`) thì hiện vòng xoay tới khi file của route về xong.
const router = createBrowserRouter([
  { element: <RootLayout />, hydrateFallbackElement: <PageLoadingFallback />, children: routes },
])

export default function App() {
  return (
    <>
      <RouterProvider router={router} />
      {/* `toast` báo thành công sau khi lưu hoặc đổi trạng thái (docs/design-system.md mục 8). */}
      <Toaster position="top-center" />
    </>
  )
}
