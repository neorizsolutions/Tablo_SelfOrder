import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../auth/hooks/useAuth';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary, MenuItem, OrderResponse } from '../../../services/api/adminApi';
import { counterBillingApi, type CounterBillResponse } from '../../../services/api/counterBillingApi';
import {
  Building2,
  ArrowRight,
  Package,
  AlertTriangle,
  QrCode,
  ListOrdered,
  FileText,
  Utensils,
  Banknote,
  Printer,
  Search,
  X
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

  // Receipt Lookup State (accessible to any staff with order.view even without CounterBilling module)
  const [showReceiptLookup, setShowReceiptLookup] = useState(false);
  const [lookupQuery, setLookupQuery] = useState('');
  const [lookupLoading, setLookupLoading] = useState(false);
  const [lookupError, setLookupError] = useState<string | null>(null);
  const [lookedUpBill, setLookedUpBill] = useState<CounterBillResponse | null>(null);

  const handleSearchReceipt = async (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    const query = lookupQuery.trim();
    if (!query) {
      setLookupError('Please enter a bill number or order ID.');
      return;
    }
    setLookupLoading(true);
    setLookupError(null);
    try {
      // First try by order number (e.g. ORD-1001)
      const res = await counterBillingApi.getBillByOrderNumber(query);
      if (res.succeeded && res.data) {
        setLookedUpBill(res.data);
      } else {
        // If not found and input looks like a GUID, try by ID
        const isGuid = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(query);
        if (isGuid) {
          const idRes = await counterBillingApi.getBillById(query);
          if (idRes.succeeded && idRes.data) {
            setLookedUpBill(idRes.data);
            return;
          }
        }
        setLookupError(res.message || 'Bill not found. Please verify the bill number.');
      }
    } catch {
      setLookupError('Failed to retrieve receipt. Please check your network and try again.');
    } finally {
      setLookupLoading(false);
    }
  };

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
  const outOfStockItems = (items || []).filter(i => i.stockTrackingEnabled && (i.stockQuantity ?? 0) <= 0).length;
  // Specific Low Stock metric (low but not out of stock)
  const lowStockButNotOut = inventoryAlerts.length - outOfStockItems;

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
            {/* Receipt Lookup & Reprint: Accessible to any staff with order.view even when CounterBilling and OnlineOrdering are disabled */}
            {(user?.role === 'PlatformAdmin' || user?.permissions?.includes('order.view')) && (
              <button
                onClick={() => {
                  setShowReceiptLookup(true);
                  setLookupError(null);
                }}
                className="inline-flex items-center gap-2 px-4 py-2.5 bg-white hover:bg-gray-50 text-gray-700 border border-gray-300 text-xs font-bold rounded-xl shadow-sm transition shrink-0 cursor-pointer"
              >
                <Printer className="w-4 h-4 text-gray-600" />
                Receipt Lookup
              </button>
            )}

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
        {/* 6 KPI Cards */}
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-4">
          <Card className="hover:border-green-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Today's Revenue</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-gray-900 mt-1 truncate">
                {loading ? '...' : `₹${(todayReports?.totalRevenue ?? 0).toFixed(2)}`}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Today</p>
            </CardContent>
          </Card>

          <Card className="hover:border-green-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Today's Orders</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-gray-900 mt-1 truncate">
                {loading ? '...' : todayReports?.totalOrders ?? 0}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Orders</p>
            </CardContent>
          </Card>

          <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Awaiting Collection</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-gray-900 mt-1 truncate">
                {loading ? '...' : todayReports?.pendingOrders ?? 0}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Ready or preparing</p>
            </CardContent>
          </Card>

          <Card className="hover:border-green-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Items Sold Today</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-gray-900 mt-1 truncate">
                {loading ? '...' : itemsSoldToday}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Units sold</p>
            </CardContent>
          </Card>

          <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Low Stock Items</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-amber-500 mt-1 truncate">
                {loading ? '...' : lowStockButNotOut}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Running low</p>
            </CardContent>
          </Card>

          <Card className="hover:border-red-500/30 transition-all flex flex-col justify-between">
            <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
              <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">Out of Stock</span>
            </CardHeader>
            <CardContent className="px-4 pb-4 pt-0">
              <div className="text-xl sm:text-2xl font-black text-red-500 mt-1 truncate">
                {loading ? '...' : outOfStockItems}
              </div>
              <p className="text-xs text-gray-400 mt-1 font-medium">Needs refill now</p>
            </CardContent>
          </Card>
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
                          <Badge variant={['COMPLETED', 'SERVED'].includes(order.status) ? 'emerald' : 'amber'} size="sm">
                            {order.status}
                          </Badge>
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



        <div className="grid grid-cols-1 gap-6">
          {/* Quick Operations */}
          <Card className="flex flex-col">
            <CardHeader>
              <CardTitle>Quick Operations</CardTitle>
              <CardDescription>Fast access to daily workflows</CardDescription>
            </CardHeader>
            <CardContent className="flex-1 flex flex-col gap-3">
              <button
                onClick={() => navigate('/scanner')}
                className="w-full p-4 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-500 hover:to-green-600 text-white font-bold rounded-xl text-sm flex items-center justify-between shadow-lg shadow-green-500/20 transition-all active:scale-[0.98]"
              >
                <div className="flex items-center gap-3">
                  <QrCode className="w-5 h-5" />
                  <span>Collection Scanner</span>
                </div>
                <ArrowRight className="w-4 h-4" />
              </button>

              <button
                onClick={() => navigate('/orders')}
                className="w-full p-3.5 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-900 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
              >
                <div className="flex items-center gap-3">
                  <ListOrdered className="w-4 h-4 text-green-600" />
                  <span>Orders</span>
                </div>
                <ArrowRight className="w-4 h-4 text-gray-400" />
              </button>

              <button
                onClick={() => navigate('/menu')}
                className="w-full p-3.5 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-900 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
              >
                <div className="flex items-center gap-3">
                  <Utensils className="w-4 h-4 text-green-600" />
                  <span>Menu Management</span>
                </div>
                <ArrowRight className="w-4 h-4 text-gray-400" />
              </button>

              <button
                onClick={() => navigate('/stock')}
                className="w-full p-3.5 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-900 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
              >
                <div className="flex items-center gap-3">
                  <Package className="w-4 h-4 text-green-600" />
                  <span>Stock Availability</span>
                </div>
                <ArrowRight className="w-4 h-4 text-gray-400" />
              </button>

              <button
                onClick={() => navigate('/reports')}
                className="w-full p-3.5 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-900 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
              >
                <div className="flex items-center gap-3">
                  <FileText className="w-4 h-4 text-green-600" />
                  <span>Reports</span>
                </div>
                <ArrowRight className="w-4 h-4 text-gray-400" />
              </button>
            </CardContent>
          </Card>
        </div>
        </>}
      </div>

      {/* ── RECEIPT LOOKUP & REPRINT MODAL (Accessible with order.view policy) ── */}
      {showReceiptLookup && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-black/60 backdrop-blur-xs">
          <div className="bg-white rounded-2xl max-w-lg w-full max-h-[90vh] overflow-y-auto shadow-2xl border border-gray-100 p-6 flex flex-col gap-4">
            <div className="flex justify-between items-center pb-3 border-b border-gray-100">
              <div className="flex items-center gap-2">
                <Printer className="w-5 h-5 text-gray-700" />
                <h3 className="text-lg font-bold text-gray-900">Receipt Lookup & Reprint</h3>
              </div>
              <button
                onClick={() => {
                  setShowReceiptLookup(false);
                  setLookedUpBill(null);
                  setLookupQuery('');
                  setLookupError(null);
                }}
                className="p-1 rounded-lg hover:bg-gray-100 text-gray-400 hover:text-gray-600 transition"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleSearchReceipt} className="flex gap-2">
              <div className="relative flex-1">
                <input
                  type="text"
                  placeholder="Enter Bill / Order Number (e.g. ORD-1001)"
                  value={lookupQuery}
                  onChange={(e) => setLookupQuery(e.target.value)}
                  className="w-full pl-9 pr-3 py-2 text-sm border border-gray-300 rounded-xl focus:outline-none focus:ring-2 focus:ring-emerald-500"
                />
                <Search className="w-4 h-4 text-gray-400 absolute left-3 top-3" />
              </div>
              <button
                type="submit"
                disabled={lookupLoading}
                className="px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-xl transition disabled:opacity-50 cursor-pointer"
              >
                {lookupLoading ? 'Searching…' : 'Search'}
              </button>
            </form>

            {lookupError && (
              <div className="p-3 bg-red-50 border border-red-200 text-red-700 text-xs rounded-xl font-medium">
                {lookupError}
              </div>
            )}

            {lookedUpBill && (
              <div className="bg-gray-50 border border-gray-200 rounded-xl p-4 space-y-3 font-mono text-xs">
                <div className="text-center pb-2 border-b border-gray-300 border-dashed">
                  <p className="font-bold text-sm text-gray-900 uppercase">{lookedUpBill.restaurantName}</p>
                  {lookedUpBill.restaurantAddress && <p className="text-[10px] text-gray-500">{lookedUpBill.restaurantAddress}</p>}
                  <p className="text-[11px] font-bold text-emerald-700 mt-1">HISTORICAL RECEIPT</p>
                </div>

                <div className="flex justify-between text-gray-600 text-[11px]">
                  <span>Bill No: <strong className="text-gray-900">{lookedUpBill.orderNumber}</strong></span>
                  <span>{new Date(lookedUpBill.paidAtUtc).toLocaleString()}</span>
                </div>
                <div className="flex justify-between text-gray-600 text-[11px]">
                  <span>Staff: {lookedUpBill.cashierName || 'Staff'}</span>
                  <span>Method: <strong className="text-gray-900">{lookedUpBill.paymentMethod}</strong></span>
                </div>

                {/* Items */}
                <div className="py-2 border-t border-b border-gray-300 border-dashed space-y-1">
                  {(lookedUpBill.items || []).map((item, idx) => (
                    <div key={idx} className="flex justify-between text-gray-800">
                      <span>{item.quantity}x {item.itemName}</span>
                      <span>₹{item.lineTotal.toFixed(2)}</span>
                    </div>
                  ))}
                </div>

                {/* Totals */}
                <div className="space-y-1 text-gray-600 text-[11px]">
                  <div className="flex justify-between">
                    <span>Subtotal</span>
                    <span>₹{lookedUpBill.subtotal.toFixed(2)}</span>
                  </div>
                  {lookedUpBill.tax > 0 && (
                    <div className="flex justify-between">
                      <span>Tax</span>
                      <span>₹{lookedUpBill.tax.toFixed(2)}</span>
                    </div>
                  )}
                  {lookedUpBill.serviceCharge > 0 && (
                    <div className="flex justify-between">
                      <span>Service Charge</span>
                      <span>₹{lookedUpBill.serviceCharge.toFixed(2)}</span>
                    </div>
                  )}
                  <div className="flex justify-between font-bold text-sm text-gray-900 border-t border-gray-300 pt-1">
                    <span>Total</span>
                    <span>₹{lookedUpBill.total.toFixed(2)}</span>
                  </div>
                  <div className="flex justify-between text-emerald-700 font-semibold pt-1">
                    <span>Cash Tendered</span>
                    <span>₹{lookedUpBill.amountTendered.toFixed(2)}</span>
                  </div>
                  <div className="flex justify-between text-emerald-700 font-bold">
                    <span>Change Given</span>
                    <span>₹{lookedUpBill.changeGiven.toFixed(2)}</span>
                  </div>
                </div>

                <div className="pt-2 flex gap-2">
                  <button
                    type="button"
                    onClick={() => window.print()}
                    className="flex-1 py-2.5 bg-gray-900 hover:bg-black text-white text-xs font-bold rounded-xl flex items-center justify-center gap-2 cursor-pointer transition shadow-xs"
                  >
                    <Printer className="w-4 h-4" />
                    Print Receipt (80mm)
                  </button>
                  <button
                    type="button"
                    onClick={() => setLookedUpBill(null)}
                    className="px-4 py-2.5 bg-gray-200 hover:bg-gray-300 text-gray-700 text-xs font-bold rounded-xl transition cursor-pointer"
                  >
                    Clear
                  </button>
                </div>
              </div>
            )}
          </div>
        </div>
      )}

      {/* ── THERMAL RECEIPT PRINT TEMPLATE (80mm width standard) ──────────── */}
      {lookedUpBill && (
        <div className="hidden print:block text-black bg-white p-2 font-mono text-xs w-[80mm] mx-auto leading-tight">
          <div className="text-center pb-2 border-b border-black border-dashed">
            <h2 className="text-base font-bold uppercase tracking-wider">
              {lookedUpBill.restaurantName}
            </h2>
            {lookedUpBill.restaurantAddress && (
              <p className="text-[10px] mt-0.5">
                {lookedUpBill.restaurantAddress}
              </p>
            )}
            {lookedUpBill.restaurantPhone && (
              <p className="text-[10px]">
                Tel: {lookedUpBill.restaurantPhone}
              </p>
            )}
            <p className="text-sm font-bold mt-1">RECEIPT REPRINT</p>
          </div>

          <div className="py-2 border-b border-black border-dashed space-y-0.5 text-[11px]">
            <div className="flex justify-between">
              <span>Bill No:</span>
              <span className="font-bold">{lookedUpBill.orderNumber}</span>
            </div>
            <div className="flex justify-between">
              <span>Date:</span>
              <span>
                {new Date(lookedUpBill.paidAtUtc).toLocaleString()}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Staff:</span>
              <span>{lookedUpBill.cashierName || 'Staff'}</span>
            </div>
            {lookedUpBill.customerName && (
              <div className="flex justify-between">
                <span>Customer:</span>
                <span>{lookedUpBill.customerName}</span>
              </div>
            )}
            {lookedUpBill.customerPhone && (
              <div className="flex justify-between">
                <span>Phone:</span>
                <span>{lookedUpBill.customerPhone}</span>
              </div>
            )}
          </div>

          {/* Line Items */}
          <div className="py-2 border-b border-black border-dashed">
            <div className="flex justify-between font-bold text-[11px] pb-1 border-b border-black border-dotted mb-1">
              <span>Item</span>
              <span>Qty x Price</span>
              <span>Total</span>
            </div>
            {(lookedUpBill.items || []).map((item, idx) => (
              <div key={idx} className="mb-1 text-[11px]">
                <div className="flex justify-between font-semibold">
                  <span className="truncate max-w-[40mm]">
                    {item.itemName}
                  </span>
                  <span>
                    {item.quantity} x ₹{item.unitPrice.toFixed(2)}
                  </span>
                  <span>₹{item.lineTotal.toFixed(2)}</span>
                </div>
                {(item.modifiers || []).map((mod, mIdx) => (
                  <div key={mIdx} className="text-[9px] text-gray-700 pl-2 flex justify-between">
                    <span>+ {mod.name}</span>
                    <span>₹{mod.price.toFixed(2)}</span>
                  </div>
                ))}
              </div>
            ))}
          </div>

          {/* Pricing Totals */}
          <div className="py-2 border-b border-black border-dashed space-y-1 text-[11px]">
            <div className="flex justify-between">
              <span>Subtotal:</span>
              <span>₹{lookedUpBill.subtotal.toFixed(2)}</span>
            </div>
            {lookedUpBill.tax > 0 && (
              <div className="flex justify-between">
                <span>Tax:</span>
                <span>₹{lookedUpBill.tax.toFixed(2)}</span>
              </div>
            )}
            {lookedUpBill.serviceCharge > 0 && (
              <div className="flex justify-between">
                <span>Service Charge:</span>
                <span>₹{lookedUpBill.serviceCharge.toFixed(2)}</span>
              </div>
            )}
            <div className="flex justify-between font-bold text-sm pt-1 border-t border-black border-dotted">
              <span>TOTAL:</span>
              <span>₹{lookedUpBill.total.toFixed(2)}</span>
            </div>
            <div className="flex justify-between text-[11px]">
              <span>Cash Tendered:</span>
              <span>₹{lookedUpBill.amountTendered.toFixed(2)}</span>
            </div>
            <div className="flex justify-between font-bold text-[11px]">
              <span>Change Given:</span>
              <span>₹{lookedUpBill.changeGiven.toFixed(2)}</span>
            </div>
          </div>

          <div className="text-center pt-3 text-[10px] text-gray-600">
            <p>Thank you for dining with us!</p>
          </div>
        </div>
      )}
    </AppShell>
  );
};
