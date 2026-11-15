import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../auth/hooks/useAuth';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary, MenuItem, OrderResponse } from '../../../services/api/adminApi';
import {
  Building2,
  Package,
  AlertTriangle,
  ListOrdered,
  Utensils,
  Banknote,
} from 'lucide-react';
import { useNavigate, Navigate } from 'react-router-dom';

const formatDate = (dateString: string) => {
  return new Date(dateString).toLocaleString('en-GB', {
    day: '2-digit',
    month: 'short',
    hour: '2-digit',
    minute: '2-digit',
    hour12: true
  }).replace(',', ',');
};

export const DashboardPage: React.FC = () => {
  const { user, tenant } = useAuth();
  const navigate = useNavigate();
  

  // Restaurant Owner State
  const [todayReports, setTodayReports] = useState<ReportsSummary | null>(null);
  const [items, setItems] = useState<MenuItem[]>([]);
  const [orders, setOrders] = useState<OrderResponse[]>([]);
  
  const [loading, setLoading] = useState(true);

  const modules = user?.enabledModules ?? tenant?.enabledModules ?? [];
  const menuOnly = modules.includes('DigitalMenu') && !modules.some(module => ['OnlineOrdering', 'CounterBilling', 'Reports'].includes(module));

  const [menuOverview, setMenuOverview] = useState<MenuItem[] | null>(null);
  const [menuError, setMenuError] = useState(false);
  const canViewMenu = user?.permissions?.includes('menu.view') === true;

  useEffect(() => {
    if (!menuOnly || !canViewMenu) return;

    let current = true;
    setMenuOverview(null);
    setMenuError(false);
    adminApi.getItems().then(result => {
      if (!current) return;
      if (result.succeeded && Array.isArray(result.data)) setMenuOverview(result.data);
      else setMenuError(true);
    }).catch(() => {
      if (current) setMenuError(true);
    });

    return () => { current = false; };
  }, [menuOnly, canViewMenu, user]);

  useEffect(() => {
    if (menuOnly) return;
    if (user?.role === 'PlatformAdmin') return;

    const loadStats = async () => {
      try {
        const todayObj = new Date();
        const todayStr = todayObj.toISOString().split('T')[0];

        const [repToday, menuRes, ordersRes] = await Promise.all([
          adminApi.getReportsSummary(todayStr, todayStr),
          adminApi.getItems(),
          adminApi.getOrders()
        ]);

        if (repToday.succeeded && repToday.data) setTodayReports(repToday.data);
        if (menuRes.succeeded && menuRes.data) setItems(Array.isArray(menuRes.data) ? menuRes.data : []);
        if (ordersRes.succeeded && ordersRes.data) {
          const ordersData = ordersRes.data as any;
          setOrders(Array.isArray(ordersData.items) ? ordersData.items : Array.isArray(ordersData) ? ordersData : []);
        }
      } catch (err) { console.error(err);
        // Failed to load dashboard statistics
      } finally {
        setLoading(false);
      }
    };

    loadStats();
  }, [user, navigate, menuOnly]);

  // Derived metrics for Restaurant Owner
  const itemsSoldToday = todayReports?.popularItems.reduce((acc, i) => acc + i.quantity, 0) ?? 0;
  
  const inventoryAlerts = useMemo(() => {
    return (items || [])
      .filter(i => i.stockTrackingEnabled && i.stockQuantity !== null && i.stockQuantity <= (i.lowStockThreshold ?? 0))
      .sort((a, b) => (a.stockQuantity ?? 0) - (b.stockQuantity ?? 0));
  }, [items]);

  const recentOrders = useMemo(() => {
    return [...(orders || [])]
      .sort((a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime())
      .slice(0, 6);
  }, [orders]);

  // Specific Out of Stock metric
  const outOfStockItems = (items || []).filter(i => i.stockTrackingEnabled && (i.availableQuantity ?? Math.max(0, (i.stockQuantity ?? 0) - (i.reservedQuantity ?? 0))) <= 0).length;
  // Specific Low Stock metric (low but not out of stock)
  const lowStockButNotOut = items.filter(item => {
    const available = item.availableQuantity ?? Math.max(0, (item.stockQuantity ?? 0) - (item.reservedQuantity ?? 0));
    return item.stockTrackingEnabled && item.isActive && item.isAvailable &&
      available > 0 && item.lowStockThreshold != null && available <= item.lowStockThreshold;
  }).length;

  // Canonical Redirect for PlatformAdmin hitting the generic dashboard route
  if (user?.role === 'PlatformAdmin') {
    return <Navigate to="/platform/dashboard" replace />;
  }

  return (
    <AppShell title={menuOnly ? "Menu workspace" : "Dashboard"}>
      <div className="space-y-6">
        {/* Welcome Banner */}
        <div className="bg-gradient-to-r from-green-50 via-white to-white border border-green-200 rounded-2xl p-6 sm:p-8 flex flex-col md:flex-row items-start md:items-center justify-between gap-4 shadow-lg shadow-black/5">
          <div>
            <div className="flex items-center gap-2 mb-2">
              <Badge variant="amber" size="sm">
                {user?.role || 'Staff'}
              </Badge>
              {tenant && (
                <span className="text-xs text-gray-500 flex items-center gap-1 font-medium">
                  <Building2 className="w-3.5 h-3.5 text-green-600" />
                  {tenant.name}
                </span>
              )}
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-gray-900 tracking-tight">
              {menuOnly ? 'Digital menu' : 'Welcome'}, {user?.name || 'User'}
            </h1>
            <p className="text-sm text-gray-500 mt-1 max-w-xl">
              {menuOnly ? 'Manage what guests see when they scan your QR code.' : "Here's what's happening at your restaurant today."}
            </p>
          </div>

          <div className="flex items-center gap-2 shrink-0">
            {(user?.role === 'PlatformAdmin' || ((user?.enabledModules ?? tenant?.enabledModules)?.includes('CounterBilling') && user?.permissions?.includes('order.create'))) && (
              <button
                onClick={() => navigate('/counter-billing')}
                className="inline-flex items-center gap-2 px-4 py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-xl shadow-sm transition shrink-0 cursor-pointer"
              >
                <Banknote className="w-4 h-4" />
                Open Counter Billing
              </button>
            )}
          </div>
        </div>

        {/* Restaurant Owner Dashboard */}
        
        {menuOnly ? (
          <div className="rounded-2xl border border-gray-200 bg-white p-5 sm:p-7">
            <h2 className="font-semibold">Manage your digital menu</h2>
            <p className="mb-3 text-sm text-gray-600">Update dishes, prices, and availability for guests scanning your QR code.</p>
            {canViewMenu && (
              <>
                {menuError && <p role="alert" className="mb-3 text-sm text-red-700">Could not load menu counts.</p>}
                {!menuError && !menuOverview && <p role="status" className="mb-3 text-sm text-gray-600">Loading menu counts…</p>}
                {menuOverview && (
                  <dl className="mb-4 grid grid-cols-2 gap-3 sm:grid-cols-4">
                    {[
                      { label: 'Total items', count: menuOverview.length },
                      { label: 'Available', count: menuOverview.filter(item => item.isActive && item.isAvailable).length },
                      { label: 'Unavailable', count: menuOverview.filter(item => item.isActive && !item.isAvailable).length },
                      { label: 'Inactive', count: menuOverview.filter(item => !item.isActive).length },
                    ].map(({ label, count }) => (
                      <div key={label} className="rounded-xl border border-emerald-100 bg-emerald-50/50 p-4">
                        <dt className="text-sm text-gray-600">{label}</dt>
                        <dd className="mt-1 text-2xl font-semibold tabular-nums text-slate-900">{count}</dd>
                      </div>
                    ))}
                  </dl>
                )}
                <button className="mr-3 mt-2 rounded-lg bg-emerald-700 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-800" onClick={() => navigate('/menu')}>Manage menu items</button>
              </>
            )}
            <button className="mt-2 rounded-lg border border-gray-300 px-4 py-2 text-sm font-semibold hover:bg-gray-50" onClick={() => navigate('/digital-menu')}>Digital menu and QR code</button>
          </div>
        ) : <>
        <div className="grid grid-cols-2 gap-3 md:grid-cols-3 xl:grid-cols-5">
          {[
            { title: "Today's Revenue", value: '₹' + (todayReports?.totalRevenue ?? 0).toFixed(2), path: '/reports?range=today' },
            { title: "Today's Orders", value: todayReports?.totalOrders ?? 0, path: '/orders?range=today' },
            { title: 'Items Sold Today', value: itemsSoldToday, path: '/reports?range=today&view=items#items-sold' },
            { title: 'Low Stock Items', value: lowStockButNotOut, path: '/stock?filter=low' },
            { title: 'Out of Stock', value: outOfStockItems, path: '/stock?filter=out' },
          ].map(({ title, value, path }) => (
            <button key={title} type="button" onClick={() => navigate(path)}
              className="rounded-xl border border-gray-200 bg-white p-4 text-left hover:border-emerald-500 focus-visible:outline-2 focus-visible:outline-emerald-600">
              <span className="block text-sm font-semibold text-gray-600">{title}</span>
              <span className="mt-2 block break-all text-xl font-bold tabular-nums text-gray-900">{loading ? '…' : value}</span>
            </button>
          ))}
        </div>



        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          {/* Live Order Activity */}
          <Card className="flex flex-col">
            <CardHeader className="flex flex-row items-center justify-between pb-4">
              <div>
                <CardTitle className="flex items-center gap-2">
                  <ListOrdered className="w-5 h-5 text-green-600" />
                  Live Order Activity
                </CardTitle>
                <CardDescription>Recent orders from your customers</CardDescription>
              </div>
              <button 
                onClick={() => navigate('/orders')}
                className="text-xs font-bold text-green-600 hover:text-green-500 transition-colors"
              >
                View all orders
              </button>
            </CardHeader>
            <CardContent className="flex-1">
              {loading ? (
                <div className="py-8 text-center text-gray-400 text-sm">Loading recent orders...</div>
              ) : recentOrders.length === 0 ? (
                <div className="py-8 text-center text-gray-400 text-sm">No orders today.</div>
              ) : (
                <div className="space-y-3">
                  {recentOrders.map(order => (
                    <div key={order.id} className="flex justify-between items-center p-3 sm:p-4 bg-gray-50 rounded-xl border border-gray-200 hover:border-gray-300 transition-colors">
                      <div className="flex flex-col min-w-0">
                        <div className="flex items-center gap-2">
                          <span className="font-bold text-gray-900">#{order.orderNumber}</span>
                          <span className="text-[11px] text-gray-400">{formatDate(order.createdAtUtc)}</span>
                        </div>
                        <span className="text-xs text-gray-500 mt-0.5 truncate max-w-[150px] sm:max-w-[200px]">
                          {order.items.map(i => `${i.quantity}x ${i.itemName}`).join(', ')}
                        </span>
                      </div>
                      <div className="flex flex-col items-end gap-1.5 shrink-0 pl-2">
                        <span className="font-bold text-gray-900">₹{order.total.toFixed(2)}</span>
                        <div className="flex gap-1.5">
                          {order.paymentStatus === 'PAID' ? (
                            <Badge variant="emerald" size="sm">PAID</Badge>
                          ) : (
                            <Badge variant="slate" size="sm">{order.paymentStatus}</Badge>
                          )}
                          {order.status.toUpperCase() !== order.paymentStatus?.toUpperCase() && (
                          <Badge variant={['COMPLETED', 'SERVED'].includes(order.status) ? 'emerald' : 'amber'} size="sm">
                            {order.status}
                          </Badge>
                          )}
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          {/* Inventory Alerts */}
          <Card className="flex flex-col">
            <CardHeader className="flex flex-row items-center justify-between pb-4">
              <div>
                <CardTitle className="flex items-center gap-2">
                  <AlertTriangle className="w-5 h-5 text-rose-500" />
                  Inventory Alerts
                </CardTitle>
                <CardDescription>Items running low on stock</CardDescription>
              </div>
              <button 
                onClick={() => navigate('/stock')}
                className="text-xs font-bold text-green-600 hover:text-green-500 transition-colors"
              >
                View stock
              </button>
            </CardHeader>
            <CardContent className="flex-1">
              {loading ? (
                <div className="py-8 text-center text-gray-400 text-sm">Checking inventory...</div>
              ) : inventoryAlerts.length === 0 ? (
                <div className="py-12 flex flex-col items-center justify-center text-gray-400">
                  <div className="w-12 h-12 bg-emerald-500/10 text-emerald-500 rounded-full flex items-center justify-center mb-3">
                    <Package className="w-6 h-6" />
                  </div>
                  <p className="text-sm font-medium">All inventory levels look good.</p>
                </div>
              ) : (
                <div className="space-y-3">
                  {inventoryAlerts.map(item => {
                    const isOutOfStock = (item.stockQuantity ?? 0) <= 0;
                    return (
                      <div key={item.id} className="flex justify-between items-center p-3 sm:p-4 bg-gray-50 rounded-xl border border-gray-200">
                        <div className="flex items-center gap-3">
                          {item.image ? (
                            <img src={item.image} alt={item.name} className="w-10 h-10 rounded-lg object-cover border border-gray-300" />
                          ) : (
                            <div className="w-10 h-10 rounded-lg bg-gray-100 flex items-center justify-center text-gray-400 border border-gray-300 shrink-0">
                              <Utensils className="w-5 h-5" />
                            </div>
                          )}
                          <div className="flex flex-col">
                            <span className="font-semibold text-gray-900">{item.name}</span>
                            <span className="text-[11px] text-gray-400">Threshold: {item.lowStockThreshold}</span>
                          </div>
                        </div>
                        <div className="flex flex-col items-end gap-1">
                          <span className={`text-xl font-black ${isOutOfStock ? 'text-rose-500' : 'text-amber-500'}`}>
                            {item.stockQuantity}
                          </span>
                          <Badge variant={isOutOfStock ? 'rose' : 'amber'} size="sm">
                            {isOutOfStock ? 'Out of Stock' : 'Low Stock'}
                          </Badge>
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}
            </CardContent>
          </Card>
        </div>



        </>}
      </div>

    </AppShell>
  );
};
