import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from '../providers/AuthProvider';
import { ProtectedRoute } from './ProtectedRoute';

// Customer Flow
import MenuPage from '../../features/customer/MenuPage';
import CheckoutPage from '../../features/customer/CheckoutPage';
import PaymentSuccessPage from '../../features/customer/PaymentSuccessPage';

// Auth Flow
import { LoginPage } from '../../features/auth/pages/LoginPage';

// Authenticated Staff Flow
import { DashboardPage } from '../../features/dashboard/pages/DashboardPage';
import { OrdersListPage } from '../../features/dashboard/pages/OrdersListPage';
import { MenuManagementPage } from '../../features/dashboard/pages/MenuManagementPage';
import { StockAvailabilityPage } from '../../features/dashboard/pages/StockAvailabilityPage';
import { ReportsDashboardPage } from '../../features/dashboard/pages/ReportsDashboardPage';
import { RestaurantSettingsPage } from '../../features/dashboard/pages/RestaurantSettingsPage';
import { RestaurantProfilePage } from '../../features/dashboard/pages/RestaurantProfilePage';
import { ScannerPage } from '../../features/scanner/ScannerPage';

// Platform Admin Flow
import { PlatformDashboardPage } from '../../features/platform/pages/PlatformDashboardPage';
import { PlatformRestaurantsPage } from '../../features/platform/pages/PlatformRestaurantsPage';
import { PlatformRestaurantProfilePage } from '../../features/platform/pages/PlatformRestaurantProfilePage';
import { PlatformOrdersPage } from '../../features/platform/pages/PlatformOrdersPage';
import { PlatformAuditLogsPage } from '../../features/platform/pages/PlatformAuditLogsPage';


export const AppRouter: React.FC = () => {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          {/* ── Customer Public Ordering Flow ──────────────────────── */}
          <Route path="/menu/:qrToken" element={<MenuPage />} />
          <Route path="/order/checkout/:qrToken/:publicOrderToken" element={<CheckoutPage />} />
          {/* Payment success page — end of customer journey */}
          <Route path="/order/success/:publicOrderToken" element={<PaymentSuccessPage />} />
          {/* Legacy tracking route redirect → success (in case of bookmarked links) */}
          <Route path="/order/track/:publicOrderToken" element={<Navigate to="/" replace />} />

          {/* ── Public Authentication Flow ───────────────────────── */}
          <Route path="/login" element={<LoginPage />} />

          {/* ── Authenticated Application Shell Routes ────────────── */}
          <Route element={<ProtectedRoute />}>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<DashboardPage />} />
            <Route path="/orders" element={<OrdersListPage />} />
            <Route path="/scanner" element={<ScannerPage />} />
            <Route path="/menu" element={<MenuManagementPage />} />
            <Route path="/stock" element={<StockAvailabilityPage />} />
            <Route path="/reports" element={<ReportsDashboardPage />} />
            <Route path="/profile" element={<RestaurantProfilePage />} />
            <Route path="/settings" element={<RestaurantSettingsPage />} />

            {/* ── Platform Admin Routes ─────────────────────────────── */}
            <Route path="/platform/dashboard" element={<PlatformDashboardPage />} />
            <Route path="/platform/restaurants" element={<PlatformRestaurantsPage />} />
            <Route path="/platform/restaurants/:id" element={<PlatformRestaurantProfilePage />} />
            <Route path="/platform/orders" element={<PlatformOrdersPage />} />
            <Route path="/platform/audit-logs" element={<PlatformAuditLogsPage />} />

          </Route>

          {/* ── Fallback Catch-all Route ─────────────────────────── */}
          <Route path="*" element={<Navigate to="/dashboard" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
};
