import { createBrowserRouter, type RouteObject } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import ProtectedRoute from '@/components/ProtectedRoute'
import RouteErrorFallback from '@/components/RouteErrorFallback'
import { Toaster } from '@/components/ui/sonner'
import AdminLayout from '@/layouts/AdminLayout'
import AuthLayout from '@/layouts/AuthLayout'
import CurrentRoleLayout from '@/layouts/CurrentRoleLayout'
import LandlordLayout from '@/layouts/LandlordLayout'
import PublicLayout from '@/layouts/PublicLayout'
import RootLayout from '@/layouts/RootLayout'
import TenantLayout from '@/layouts/TenantLayout'
import AdminDashboardPage from '@/pages/admin/AdminDashboardPage'
import AuditLogPage from '@/pages/admin/AuditLogPage'
import LandlordApplicationListPage from '@/pages/admin/LandlordApplicationListPage'
import LandlordApplicationReviewPage from '@/pages/admin/LandlordApplicationReviewPage'
import UserListPage from '@/pages/admin/UserListPage'
import ForgotPasswordPage from '@/pages/auth/ForgotPasswordPage'
import LoginPage from '@/pages/auth/LoginPage'
import RegisterPage from '@/pages/auth/RegisterPage'
import ResetPasswordPage from '@/pages/auth/ResetPasswordPage'
import BankAccountPage from '@/pages/landlord/BankAccountPage'
import ContractFormPage from '@/pages/landlord/ContractFormPage'
import InvoiceFormPage from '@/pages/landlord/InvoiceFormPage'
import LandlordContractDetailPage from '@/pages/landlord/LandlordContractDetailPage'
import LandlordContractListPage from '@/pages/landlord/LandlordContractListPage'
import LandlordDashboardPage from '@/pages/landlord/LandlordDashboardPage'
import LandlordInvoiceDetailPage from '@/pages/landlord/LandlordInvoiceDetailPage'
import LandlordInvoiceListPage from '@/pages/landlord/LandlordInvoiceListPage'
import LandlordMaintenanceRequestDetailPage from '@/pages/landlord/LandlordMaintenanceRequestDetailPage'
import LandlordMaintenanceRequestListPage from '@/pages/landlord/LandlordMaintenanceRequestListPage'
import LandlordRentalRequestDetailPage from '@/pages/landlord/LandlordRentalRequestDetailPage'
import LandlordRentalRequestListPage from '@/pages/landlord/LandlordRentalRequestListPage'
import LandlordRoomDetailPage from '@/pages/landlord/LandlordRoomDetailPage'
import PropertyDetailPage from '@/pages/landlord/PropertyDetailPage'
import PropertyFormPage from '@/pages/landlord/PropertyFormPage'
import PropertyListPage from '@/pages/landlord/PropertyListPage'
import RoomFormPage from '@/pages/landlord/RoomFormPage'
import SettlementPage from '@/pages/landlord/SettlementPage'
import NotFoundPage from '@/pages/public/NotFoundPage'
import RoomPublicDetailPage from '@/pages/public/RoomPublicDetailPage'
import SearchPage from '@/pages/public/SearchPage'
import AccountPage from '@/pages/shared/AccountPage'
import NotificationsPage from '@/pages/shared/NotificationsPage'
import LandlordApplicationPage from '@/pages/tenant/LandlordApplicationPage'
import MockGatewayPage from '@/pages/tenant/MockGatewayPage'
import PaymentResultPage from '@/pages/tenant/PaymentResultPage'
import ReportMaintenanceRequestPage from '@/pages/tenant/ReportMaintenanceRequestPage'
import RoommateInvitationsPage from '@/pages/tenant/RoommateInvitationsPage'
import RoommateMatchesPage from '@/pages/tenant/RoommateMatchesPage'
import RoommateProfilePage from '@/pages/tenant/RoommateProfilePage'
import TenantContractDetailPage from '@/pages/tenant/TenantContractDetailPage'
import TenantContractListPage from '@/pages/tenant/TenantContractListPage'
import TenantDashboardPage from '@/pages/tenant/TenantDashboardPage'
import TenantInvoiceDetailPage from '@/pages/tenant/TenantInvoiceDetailPage'
import TenantInvoiceListPage from '@/pages/tenant/TenantInvoiceListPage'
import TenantMaintenanceRequestDetailPage from '@/pages/tenant/TenantMaintenanceRequestDetailPage'
import TenantMaintenanceRequestListPage from '@/pages/tenant/TenantMaintenanceRequestListPage'
import TenantRentalRequestDetailPage from '@/pages/tenant/TenantRentalRequestDetailPage'
import TenantRentalRequestListPage from '@/pages/tenant/TenantRentalRequestListPage'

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
              { path: '/account', element: <AccountPage /> },
              // Admin không có màn Thông báo (docs/frontend-screens.md mục 1, 8.4)
              {
                element: <ProtectedRoute roles={['Tenant', 'Landlord']} />,
                children: [{ path: '/notifications', element: <NotificationsPage /> }],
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
        element: <TenantLayout />,
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, element: <TenantDashboardPage /> },
              { path: 'landlord-application', element: <LandlordApplicationPage /> },
              { path: 'rental-requests', element: <TenantRentalRequestListPage /> },
              { path: 'rental-requests/:id', element: <TenantRentalRequestDetailPage /> },
              { path: 'contracts', element: <TenantContractListPage /> },
              { path: 'contracts/:id', element: <TenantContractDetailPage /> },
              { path: 'invoices', element: <TenantInvoiceListPage /> },
              { path: 'invoices/:id', element: <TenantInvoiceDetailPage /> },
              { path: 'payments/:code', element: <PaymentResultPage /> },
              { path: 'maintenance-requests', element: <TenantMaintenanceRequestListPage /> },
              { path: 'maintenance-requests/new', element: <ReportMaintenanceRequestPage /> },
              { path: 'maintenance-requests/:id', element: <TenantMaintenanceRequestDetailPage /> },
              { path: 'roommate', element: <RoommateMatchesPage /> },
              { path: 'roommate/profile', element: <RoommateProfilePage /> },
              { path: 'roommate/invitations', element: <RoommateInvitationsPage /> },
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
      { path: ':code', element: <MockGatewayPage /> },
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
        element: <LandlordLayout />,
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, element: <LandlordDashboardPage /> },
              { path: 'properties', element: <PropertyListPage /> },
              { path: 'properties/new', element: <PropertyFormPage /> },
              { path: 'properties/:id', element: <PropertyDetailPage /> },
              { path: 'properties/:id/edit', element: <PropertyFormPage /> },
              { path: 'properties/:propertyId/rooms/new', element: <RoomFormPage /> },
              { path: 'rooms/:id', element: <LandlordRoomDetailPage /> },
              { path: 'rooms/:id/edit', element: <RoomFormPage /> },
              { path: 'bank-account', element: <BankAccountPage /> },
              { path: 'rental-requests', element: <LandlordRentalRequestListPage /> },
              { path: 'rental-requests/:id', element: <LandlordRentalRequestDetailPage /> },
              { path: 'contracts', element: <LandlordContractListPage /> },
              { path: 'contracts/new', element: <ContractFormPage /> },
              { path: 'contracts/:id', element: <LandlordContractDetailPage /> },
              { path: 'contracts/:id/edit', element: <ContractFormPage /> },
              { path: 'contracts/:id/invoices/new', element: <InvoiceFormPage /> },
              { path: 'contracts/:id/settlement', element: <SettlementPage /> },
              { path: 'invoices', element: <LandlordInvoiceListPage /> },
              { path: 'invoices/:id', element: <LandlordInvoiceDetailPage /> },
              { path: 'invoices/:id/edit', element: <InvoiceFormPage /> },
              { path: 'maintenance-requests', element: <LandlordMaintenanceRequestListPage /> },
              { path: 'maintenance-requests/:id', element: <LandlordMaintenanceRequestDetailPage /> },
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
        element: <AdminLayout />,
        children: [
          {
            // Lỗi khi vẽ một trang chỉ thay phần nội dung, giữ menu để sang trang khác.
            errorElement: <RouteErrorFallback />,
            children: [
              { index: true, element: <AdminDashboardPage /> },
              { path: 'landlord-applications', element: <LandlordApplicationListPage /> },
              { path: 'landlord-applications/:id', element: <LandlordApplicationReviewPage /> },
              { path: 'users', element: <UserListPage /> },
              { path: 'audit-logs', element: <AuditLogPage /> },
              { path: '*', element: <NotFoundPage /> },
            ],
          },
        ],
      },
    ],
  },
]

// `RootLayout` bọc mọi route để gắn `ScrollRestoration` một lần cho cả ứng dụng.
const router = createBrowserRouter([{ element: <RootLayout />, children: routes }])

export default function App() {
  return (
    <>
      <RouterProvider router={router} />
      {/* `toast` báo thành công sau khi lưu hoặc đổi trạng thái (docs/design-system.md mục 8). */}
      <Toaster position="top-center" />
    </>
  )
}
