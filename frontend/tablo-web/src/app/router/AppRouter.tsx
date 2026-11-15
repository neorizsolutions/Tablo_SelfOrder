import { SupportPage } from '../../features/platform/SupportPage';
import React, { Suspense } from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from '../providers/AuthProvider';
import { ProtectedRoute } from './ProtectedRoute';

// Customer Flow
import MenuPage from '../../features/customer/MenuPage';
import CheckoutPage from '../../features/customer/CheckoutPage';
import PaymentSuccessPage from '../../features/customer/PaymentSuccessPage';
import DigitalMenuPage from '../../features/customer/DigitalMenuPage';

// Auth Flow
import { LoginPage } from '../../features/auth/pages/LoginPage';

// Public Overview Flow
const ProductOverviewPage = React.lazy(() => import('../../features/overview/pages/ProductOverviewPage').then(module => ({ default: module.ProductOverviewPage })));

// Authenticated Staff Flow
const DashboardPage = React.lazy(() => import('../../features/dashboard/pages/DashboardPage').then(module => ({ default: module.DashboardPage })));
const OrdersListPage = React.lazy(() => import('../../features/dashboard/pages/OrdersListPage').then(module => ({ default: module.OrdersListPage })));
const MenuManagementPage = React.lazy(() => import('../../features/dashboard/pages/MenuManagementPage').then(module => ({ default: module.MenuManagementPage })));
const StockAvailabilityPage = React.lazy(() => import('../../features/dashboard/pages/StockAvailabilityPage').then(module => ({ default: module.StockAvailabilityPage })));
const ReportsDashboardPage = React.lazy(() => import('../../features/dashboard/pages/ReportsDashboardPage').then(module => ({ default: module.ReportsDashboardPage })));
const RestaurantSettingsPage = React.lazy(() => import('../../features/dashboard/pages/RestaurantSettingsPage').then(module => ({ default: module.RestaurantSettingsPage })));
const RestaurantProfilePage = React.lazy(() => import('../../features/dashboard/pages/RestaurantProfilePage').then(module => ({ default: module.RestaurantProfilePage })));
const ScannerPage = React.lazy(() => import('../../features/scanner/ScannerPage').then(module => ({ default: module.ScannerPage })));
const DigitalMenuManagementPage = React.lazy(() => import('../../features/digital-menu/pages/DigitalMenuManagementPage').then(module => ({ default: module.DigitalMenuManagementPage })));
const CounterBillingPage = React.lazy(() => import('../../features/counter-billing/pages/CounterBillingPage').then(module => ({ default: module.CounterBillingPage })));

// Platform Admin Flow
const PlatformDashboardPage = React.lazy(() => import('../../features/platform/pages/PlatformDashboardPage').then(module => ({ default: module.PlatformDashboardPage })));
const PlatformBusinessPage = React.lazy(() => import('../../features/platform/pages/PlatformBusinessPage').then(module => ({ default: module.PlatformBusinessPage })));
const PlatformOperationsPage = React.lazy(() => import('../../features/platform/pages/PlatformOperationsPage').then(module => ({ default: module.PlatformOperationsPage })));
const PlatformRestaurantsPage = React.lazy(() => import('../../features/platform/pages/PlatformRestaurantsPage').then(module => ({ default: module.PlatformRestaurantsPage })));
const PlatformRestaurantProfilePage = React.lazy(() => import('../../features/platform/pages/PlatformRestaurantProfilePage').then(module => ({ default: module.PlatformRestaurantProfilePage })));
const PlatformOrdersPage = React.lazy(() => import('../../features/platform/pages/PlatformOrdersPage').then(module => ({ default: module.PlatformOrdersPage })));
const PlatformAuditLogsPage = React.lazy(() => import('../../features/platform/pages/PlatformAuditLogsPage').then(module => ({ default: module.PlatformAuditLogsPage })));
const PlatformExceptionLogsPage = React.lazy(() => import('../../features/platform/pages/PlatformExceptionLogsPage').then(module => ({ default: module.PlatformExceptionLogsPage })));

const PageLoader = () => (
  <div className="flex items-center justify-center min-h-[50vh]">
    <div className="w-8 h-8 border-4 border-indigo-600 border-t-transparent rounded-full animate-spin"></div>
  </div>
);

export const AppRouter: React.FC = () => {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Suspense fallback={<PageLoader />}>
          <Routes>
            {/* ── Customer Public Digital Menu Flow ────────────────── */}
            <Route path="/digital-menu/:qrToken" element={<DigitalMenuPage />} />

            {/* ── Customer Public Ordering Flow ──────────────────────── */}
            <Route path="/menu/:qrToken" element={<MenuPage />} />
            <Route path="/order/checkout/:qrToken/:publicOrderToken" element={<CheckoutPage />} />
            {/* Payment success page — end of customer journey */}
            <Route path="/order/success/:publicOrderToken" element={<PaymentSuccessPage />} />
            {/* Legacy tracking route redirect → success (in case of bookmarked links) */}
            <Route path="/order/track/:publicOrderToken" element={<Navigate to="/" replace />} />

            {/* ── Public Product Overview Flow ───────────────────── */}
            <Route path="/" element={<ProductOverviewPage />} />

            {/* ── Public Authentication Flow ───────────────────────── */}
            <Route path="/login" element={<LoginPage />} />

            {/* ── Authenticated Application Shell Routes ────────────── */}
            <Route element={<ProtectedRoute />}>
              <Route path="/dashboard" element={<DashboardPage />} />
              <Route path="/menu" element={<MenuManagementPage />} />
              <Route element={<ProtectedRoute requiresInventory />}>
                <Route path="/stock" element={<StockAvailabilityPage />} />
              </Route>
              <Route path="/dashboard/stock" element={<Navigate to="/stock" replace />} />
              <Route path="/profile" element={<RestaurantProfilePage />} />
              <Route path="/support" element={<SupportPage showEmergencyEmail />} />
              <Route path="/settings" element={<RestaurantSettingsPage />} />

              {/* Module-gated routes */}
              <Route element={<ProtectedRoute requiredModule="CounterBilling" requiredPermission="order.create" />}>
                <Route path="/counter-billing" element={<CounterBillingPage />} />
              </Route>

              <Route element={<ProtectedRoute requiredModule="DigitalMenu" />}>
                <Route path="/digital-menu" element={<DigitalMenuManagementPage />} />
              </Route>

              <Route element={<ProtectedRoute requiredModule="OnlineOrdering" />}>
                <Route path="/orders" element={<OrdersListPage />} />
              </Route>

              <Route element={<ProtectedRoute requiredModule="CollectionScanner" />}>
                <Route path="/scanner" element={<ScannerPage />} />
              </Route>

              <Route element={<ProtectedRoute requiredModule="Reports" requiredPermission="reports.view" />}>
                <Route path="/reports" element={<ReportsDashboardPage />} />
              </Route>
            </Route>

            {/* ── Platform Admin Routes ─────────────────────────────── */}
            <Route element={<ProtectedRoute requiredRole="PlatformAdmin" />}>
              <Route path="/platform/dashboard" element={<PlatformDashboardPage />} />
              <Route path="/platform/billing" element={<PlatformBusinessPage key="payment" kind="payment" />} />
              <Route path="/platform/business-reports" element={<PlatformBusinessPage key="reports" kind="reports" />} />
              <Route path="/platform/attention" element={<PlatformOperationsPage key="attention" mode="attention" />} />
              <Route path="/platform/renewals" element={<PlatformOperationsPage key="renewals" mode="renewals" />} />
              <Route path="/platform/restaurants" element={<PlatformRestaurantsPage />} />
              <Route path="/platform/restaurants/:id" element={<PlatformRestaurantProfilePage />} />
              <Route path="/platform/orders" element={<PlatformOrdersPage />} />
              <Route path="/platform/support" element={<SupportPage />} />
              <Route path="/platform/audit-logs" element={<PlatformAuditLogsPage />} />
              <Route path="/platform/exception-logs" element={<PlatformExceptionLogsPage />} />
            </Route>

            {/* ── Fallback Catch-all Route ─────────────────────────── */}
            <Route path="*" element={<Navigate to="/dashboard" replace />} />
          </Routes>
        </Suspense>
      </AuthProvider>
    </BrowserRouter>
  );
};
