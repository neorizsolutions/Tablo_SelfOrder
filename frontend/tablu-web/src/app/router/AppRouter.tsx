import React from 'react';
import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom';
import { AuthProvider } from '../providers/AuthProvider';
import { ProtectedRoute } from './ProtectedRoute';

// Customer Flow
import MenuPage from '../../features/customer/MenuPage';
import CheckoutPage from '../../features/customer/CheckoutPage';
import TrackOrderPage from '../../features/customer/TrackOrderPage';

// Auth Flow
import { LoginPage } from '../../features/auth/pages/LoginPage';

// Authenticated Staff Flow
import { DashboardPage } from '../../features/dashboard/pages/DashboardPage';
import { PlaceholderPage } from '../../features/placeholder/pages/PlaceholderPage';
import { DiagnosticsPage } from '../../features/diagnostics/pages/DiagnosticsPage';

export const AppRouter: React.FC = () => {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          {/* ── Customer Public Ordering Flow ──────────────────────── */}
          <Route path="/menu/:qrToken" element={<MenuPage />} />
          <Route path="/order/checkout/:qrToken" element={<CheckoutPage />} />
          <Route path="/order/track/:publicOrderToken" element={<TrackOrderPage />} />

          {/* ── Public Authentication Flow ───────────────────────── */}
          <Route path="/login" element={<LoginPage />} />

          {/* ── Authenticated Application Shell Routes ────────────── */}
          <Route element={<ProtectedRoute />}>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<DashboardPage />} />
            <Route path="/menu" element={<PlaceholderPage title="Menu Management" description="Create, edit, and organize restaurant categories, items, and pricing." />} />
            <Route path="/tables" element={<PlaceholderPage title="Tables & QR Management" description="Manage table layouts, assign QR tokens, and generate ordering codes." />} />
            <Route path="/orders" element={<PlaceholderPage title="Orders Management" description="View live restaurant orders, change order statuses, and print receipts." />} />
            <Route path="/kitchen" element={<PlaceholderPage title="Kitchen Display System (KDS)" description="Real-time kitchen order queue for chefs and kitchen staff." />} />
            <Route path="/waiter" element={<PlaceholderPage title="Waiter Terminal" description="Order taking interface for waitstaff with table status overview." />} />
            <Route path="/employees" element={<PlaceholderPage title="Employee Management" description="Manage staff accounts, assign roles, and configure permissions." />} />
            <Route path="/reports" element={<PlaceholderPage title="Reports & Analytics" description="Sales summaries, popular menu items, and peak hour performance reports." />} />
            <Route path="/settings" element={<PlaceholderPage title="Restaurant Settings" description="Configure business profile, currency, taxes, and operating hours." />} />
            <Route path="/diagnostics" element={<DiagnosticsPage />} />
          </Route>

          {/* ── Fallback Catch-all Route ─────────────────────────── */}
          <Route path="*" element={<Navigate to="/dashboard" replace />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  );
};
