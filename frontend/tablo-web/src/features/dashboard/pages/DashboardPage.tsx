import React, { useState, useEffect, useMemo } from 'react';
import { useAuth } from '../../auth/hooks/useAuth';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary, PlatformDashboardSummary, MenuItem, OrderResponse } from '../../../services/api/adminApi';
import {
  ShoppingBag,
  IndianRupee,
  Building2,
  TrendingUp,
  ArrowRight,
  Package,
  AlertTriangle,
  BarChart3,
  QrCode,
  ListOrdered,
  FileText,
  Utensils
} from 'lucide-react';
import { useNavigate } from 'react-router-dom';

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
  
  // Platform Admin State
  const [platformStats, setPlatformStats] = useState<PlatformDashboardSummary | null>(null);
  
  // Restaurant Owner State
  const [todayReports, setTodayReports] = useState<ReportsSummary | null>(null);
  const [periodReports, setPeriodReports] = useState<ReportsSummary | null>(null);
  const [items, setItems] = useState<MenuItem[]>([]);
  const [orders, setOrders] = useState<OrderResponse[]>([]);
  
  const [loading, setLoading] = useState(true);
  
  // Chart controls
  const [chartPeriod, setChartPeriod] = useState<'today' | '7days' | '30days'>('7days');
  const [chartMetric, setChartMetric] = useState<'revenue' | 'orders'>('revenue');

  useEffect(() => {
    const loadStats = async () => {
      try {
        if (user && user.role === 'PlatformAdmin') {
          const res = await adminApi.getPlatformDashboardSummary();
          if (res.succeeded && res.data) {
            setPlatformStats(res.data);
          }
        } else {
          const todayObj = new Date();
          const todayStr = todayObj.toISOString().split('T')[0];
          
          const thirtyDaysObj = new Date();
          thirtyDaysObj.setDate(thirtyDaysObj.getDate() - 29);
          const thirtyDaysStr = thirtyDaysObj.toISOString().split('T')[0];

          const [repToday, repPeriod, menuRes, ordersRes] = await Promise.all([
            adminApi.getReportsSummary(todayStr, todayStr),
            adminApi.getReportsSummary(thirtyDaysStr, todayStr),
            adminApi.getItems(),
            adminApi.getOrders()
          ]);

          if (repToday.succeeded && repToday.data) setTodayReports(repToday.data);
          if (repPeriod.succeeded && repPeriod.data) setPeriodReports(repPeriod.data);
          if (menuRes.succeeded && menuRes.data) setItems(menuRes.data);
          if (ordersRes.succeeded && ordersRes.data) setOrders(ordersRes.data);
        }
      } catch (err) {
        console.error('Failed to load dashboard statistics', err);
      } finally {
        setLoading(false);
      }
    };

    loadStats();
  }, [user, navigate]);

  // Derived metrics for Restaurant Owner
  const itemsSoldToday = todayReports?.popularItems.reduce((acc, i) => acc + i.quantity, 0) ?? 0;
  
  const inventoryAlerts = useMemo(() => {
    return items
      .filter(i => i.stockTrackingEnabled && i.stockQuantity !== null && i.stockQuantity <= (i.lowStockThreshold ?? 0))
      .sort((a, b) => (a.stockQuantity ?? 0) - (b.stockQuantity ?? 0));
  }, [items]);

  const recentOrders = useMemo(() => {
    return [...orders]
      .sort((a, b) => new Date(b.createdAtUtc).getTime() - new Date(a.createdAtUtc).getTime())
      .slice(0, 6);
  }, [orders]);

  const topSelling = useMemo(() => {
    return periodReports?.popularItems.slice(0, 5) ?? [];
  }, [periodReports]);

  const chartData = useMemo(() => {
    if (!periodReports) return [];
    if (chartPeriod === '30days') return periodReports.dailySales;
    if (chartPeriod === '7days') return periodReports.dailySales.slice(-7);
    if (chartPeriod === 'today') return periodReports.dailySales.slice(-1);
    return [];
  }, [periodReports, chartPeriod]);

  return (
    <AppShell title="Dashboard">
      <div className="space-y-6">
        {/* Welcome Banner */}
        <div className="bg-gradient-to-r from-amber-500/10 via-slate-900 to-slate-900 border border-amber-500/20 rounded-2xl p-6 sm:p-8 flex flex-col md:flex-row items-start md:items-center justify-between gap-4 shadow-lg shadow-black/20">
          <div>
            <div className="flex items-center gap-2 mb-2">
              <Badge variant="amber" size="sm">
                {user?.role || 'Staff'}
              </Badge>
              {tenant && user?.role !== 'PlatformAdmin' && (
                <span className="text-xs text-slate-400 flex items-center gap-1 font-medium">
                  <Building2 className="w-3.5 h-3.5 text-amber-400" />
                  {tenant.name}
                </span>
              )}
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-100 tracking-tight">
              Good morning, {user?.name || 'User'}
            </h1>
            <p className="text-sm text-slate-400 mt-1 max-w-xl">
              {user?.role === 'PlatformAdmin' 
                ? 'Tablo Platform Dashboard. Monitor SaaS metrics, revenue, and active restaurants across the network.'
                : 'Here\'s what\'s happening at your restaurant today.'}
            </p>
          </div>

          <div className="flex items-center gap-3 bg-slate-950/60 p-3.5 rounded-xl border border-slate-800 shrink-0">
            <div className="w-3 h-3 rounded-full bg-emerald-500 animate-pulse" />
            <div>
              <p className="text-xs font-semibold text-slate-200">Backend System Online</p>
              <p className="text-[10px] text-slate-400 font-mono">v1.0 • Connected</p>
            </div>
          </div>
        </div>

        {user?.role === 'PlatformAdmin' ? (
          <>
            {/* Real-time KPI Cards for PlatformAdmin */}
            <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-6">
              <Card className="hover:border-amber-500/35 transition-all">
                <CardHeader className="pb-2 border-none mb-0">
                  <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Total Revenue</span>
                  <div className="p-2 bg-amber-500/10 rounded-lg text-amber-400">
                    <IndianRupee className="w-5 h-5" />
                  </div>
                </CardHeader>
                <CardContent>
                  <div className="text-2xl font-black text-slate-100">
                    {loading ? '...' : `₹${(platformStats?.totalRevenue ?? 0).toFixed(2)}`}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                    Platform-wide all-time revenue
                  </p>
                </CardContent>
              </Card>

              <Card className="hover:border-emerald-500/35 transition-all">
                <CardHeader className="pb-2 border-none mb-0">
                  <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Today's Revenue</span>
                  <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
                    <TrendingUp className="w-5 h-5" />
                  </div>
                </CardHeader>
                <CardContent>
                  <div className="text-2xl font-black text-slate-100">
                    {loading ? '...' : `₹${(platformStats?.todayRevenue ?? 0).toFixed(2)}`}
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    From {platformStats?.todayPaidOrders ?? 0} paid orders today
                  </p>
                </CardContent>
              </Card>

              <Card className="hover:border-sky-500/35 transition-all">
                <CardHeader className="pb-2 border-none mb-0">
                  <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Active Restaurants</span>
                  <div className="p-2 bg-sky-500/10 rounded-lg text-sky-400">
                    <Building2 className="w-5 h-5" />
                  </div>
                </CardHeader>
                <CardContent>
                  <div className="text-2xl font-black text-slate-100">
                    {loading ? '...' : platformStats?.activeRestaurants ?? 0}
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    Out of {platformStats?.totalRestaurants ?? 0} total restaurants
                  </p>
                </CardContent>
              </Card>

              <Card className="hover:border-purple-500/35 transition-all">
                <CardHeader className="pb-2 border-none mb-0">
                  <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Total Orders</span>
                  <div className="p-2 bg-purple-500/10 rounded-lg text-purple-400">
                    <ShoppingBag className="w-5 h-5" />
                  </div>
                </CardHeader>
                <CardContent>
                  <div className="text-2xl font-black text-slate-100">
                    {loading ? '...' : platformStats?.totalOrders ?? 0}
                  </div>
                  <p className="text-xs text-slate-500 mt-1">
                    All-time platform orders
                  </p>
                </CardContent>
              </Card>
            </div>
            
            <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
              {/* Recent Orders for PlatformAdmin */}
              <Card>
                <CardHeader>
                  <div>
                    <CardTitle>Recent Orders</CardTitle>
                    <CardDescription>Latest orders across all restaurants</CardDescription>
                  </div>
                </CardHeader>
                <CardContent>
                  {loading ? (
                    <p className="text-sm text-slate-500 py-4">Loading orders...</p>
                  ) : !platformStats?.recentOrders || platformStats.recentOrders.length === 0 ? (
                    <p className="text-sm text-slate-500 py-4">No orders recorded yet.</p>
                  ) : (
                    <div className="space-y-3.5">
                      {platformStats.recentOrders.map((order, idx) => (
                        <div 
                          key={idx} 
                          className="flex justify-between items-center p-3 bg-slate-900/60 rounded-xl border border-slate-800 text-sm cursor-pointer hover:border-purple-500/50 transition-all"
                          onClick={() => navigate('/orders')}
                        >
                          <div className="flex flex-col">
                            <span className="font-semibold text-slate-200">#{order.orderNumber}</span>
                            <span className="text-[10px] text-slate-500">{order.restaurantName} • {formatDate(order.createdAtUtc)}</span>
                          </div>
                          <div className="flex items-center gap-4">
                            <Badge variant={order.status === 'PAID' ? 'emerald' : 'sky'} size="sm">
                              {order.status}
                            </Badge>
                            <span className="font-bold text-slate-100 w-16 text-right">₹{order.total.toFixed(2)}</span>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </CardContent>
              </Card>

              {/* Recent Restaurants for PlatformAdmin */}
              <Card>
                <CardHeader>
                  <div>
                    <CardTitle>Recent Restaurants</CardTitle>
                    <CardDescription>Latest joined tenants</CardDescription>
                  </div>
                </CardHeader>
                <CardContent>
                  {loading ? (
                    <p className="text-sm text-slate-500 py-4">Loading restaurants...</p>
                  ) : !platformStats?.recentRestaurants || platformStats.recentRestaurants.length === 0 ? (
                    <p className="text-sm text-slate-500 py-4">No restaurants found.</p>
                  ) : (
                    <div className="space-y-3.5">
                      {platformStats.recentRestaurants.map((rest, idx) => (
                        <div 
                          key={idx} 
                          className="flex justify-between items-center p-3 bg-slate-900/60 rounded-xl border border-slate-800 text-sm cursor-pointer hover:border-purple-500/50 transition-all"
                          onClick={() => navigate('/platform/restaurants')}
                        >
                          <div className="flex flex-col">
                            <span className="font-semibold text-slate-200">{rest.name}</span>
                            <span className="text-[10px] text-slate-500">{rest.ownerUsername} • Joined {new Date(rest.createdAtUtc).toLocaleDateString()}</span>
                          </div>
                          <div>
                            <Badge variant={rest.isActive ? 'emerald' : 'rose'} size="sm">
                              {rest.isActive ? 'ACTIVE' : 'DISABLED'}
                            </Badge>
                          </div>
                        </div>
                      ))}
                    </div>
                  )}
                </CardContent>
              </Card>
            </div>
          </>
        ) : (
          <>
            {/* Restaurant Owner Dashboard */}
            
            {/* 6 KPI Cards */}
            <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-4">
              <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Today's Revenue</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-slate-100 mt-1 truncate">
                    {loading ? '...' : `₹${(todayReports?.totalRevenue ?? 0).toFixed(2)}`}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Today</p>
                </CardContent>
              </Card>

              <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Today's Orders</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-slate-100 mt-1 truncate">
                    {loading ? '...' : todayReports?.totalOrders ?? 0}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Orders</p>
                </CardContent>
              </Card>

              <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Paid Orders</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-slate-100 mt-1 truncate">
                    {loading ? '...' : todayReports?.completedOrders ?? 0}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Successfully paid</p>
                </CardContent>
              </Card>

              <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Pending Collection</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-slate-100 mt-1 truncate">
                    {loading ? '...' : todayReports?.pendingOrders ?? 0}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Awaiting collection</p>
                </CardContent>
              </Card>

              <Card className="hover:border-amber-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Items Sold Today</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-slate-100 mt-1 truncate">
                    {loading ? '...' : itemsSoldToday}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Units sold</p>
                </CardContent>
              </Card>

              <Card className="hover:border-red-500/30 transition-all flex flex-col justify-between">
                <CardHeader className="pb-1 border-none mb-0 px-4 pt-4">
                  <span className="text-[11px] font-bold text-slate-400 uppercase tracking-wider">Low Stock Items</span>
                </CardHeader>
                <CardContent className="px-4 pb-4 pt-0">
                  <div className="text-xl sm:text-2xl font-black text-red-400 mt-1 truncate">
                    {loading ? '...' : inventoryAlerts.length}
                  </div>
                  <p className="text-xs text-slate-500 mt-1 font-medium">Needs attention</p>
                </CardContent>
              </Card>
            </div>

            {/* Revenue & Order Performance Chart */}
            <Card className="overflow-hidden">
              <CardHeader className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-slate-800 bg-slate-900/20 pb-4">
                <div>
                  <CardTitle className="flex items-center gap-2">
                    <BarChart3 className="w-5 h-5 text-amber-500" />
                    Revenue & Order Performance
                  </CardTitle>
                  <CardDescription>Analyze your daily sales and order volume</CardDescription>
                </div>
                <div className="flex flex-wrap items-center gap-3">
                  <div className="flex bg-slate-900 border border-slate-800 rounded-lg p-1">
                    <button 
                      onClick={() => setChartMetric('revenue')}
                      className={`px-3 py-1.5 text-xs font-bold rounded-md transition-colors ${chartMetric === 'revenue' ? 'bg-slate-800 text-amber-500' : 'text-slate-400 hover:text-slate-200'}`}
                    >
                      Revenue
                    </button>
                    <button 
                      onClick={() => setChartMetric('orders')}
                      className={`px-3 py-1.5 text-xs font-bold rounded-md transition-colors ${chartMetric === 'orders' ? 'bg-slate-800 text-amber-500' : 'text-slate-400 hover:text-slate-200'}`}
                    >
                      Orders
                    </button>
                  </div>
                  <div className="flex bg-slate-900 border border-slate-800 rounded-lg p-1">
                    <button 
                      onClick={() => setChartPeriod('today')}
                      className={`px-3 py-1.5 text-xs font-bold rounded-md transition-colors ${chartPeriod === 'today' ? 'bg-slate-800 text-slate-200' : 'text-slate-400 hover:text-slate-200'}`}
                    >
                      Today
                    </button>
                    <button 
                      onClick={() => setChartPeriod('7days')}
                      className={`px-3 py-1.5 text-xs font-bold rounded-md transition-colors ${chartPeriod === '7days' ? 'bg-slate-800 text-slate-200' : 'text-slate-400 hover:text-slate-200'}`}
                    >
                      7 Days
                    </button>
                    <button 
                      onClick={() => setChartPeriod('30days')}
                      className={`px-3 py-1.5 text-xs font-bold rounded-md transition-colors ${chartPeriod === '30days' ? 'bg-slate-800 text-slate-200' : 'text-slate-400 hover:text-slate-200'}`}
                    >
                      30 Days
                    </button>
                  </div>
                </div>
              </CardHeader>
              <CardContent className="pt-6">
                {loading ? (
                  <div className="h-64 flex items-center justify-center text-slate-500">Loading performance data...</div>
                ) : chartData.length === 0 ? (
                  <div className="h-64 flex items-center justify-center text-slate-500">No data available for this period.</div>
                ) : (
                  <div className="h-64 flex items-end gap-1 sm:gap-2">
                    {chartData.map((d, i) => {
                      const maxVal = Math.max(...chartData.map(x => chartMetric === 'revenue' ? x.sales : x.ordersCount), 1);
                      const val = chartMetric === 'revenue' ? d.sales : d.ordersCount;
                      const pct = Math.max((val / maxVal) * 100, 2); // At least 2% height so it's visible
                      const dateObj = new Date(d.date);
                      const label = chartPeriod === 'today' 
                        ? 'Today'
                        : dateObj.toLocaleDateString(undefined, { month: 'short', day: 'numeric' });

                      return (
                        <div key={i} className="flex-1 flex flex-col items-center justify-end h-full group relative">
                          <div className="w-full max-w-[40px] bg-slate-800 rounded-t-md relative flex items-end justify-center h-[calc(100%-24px)]">
                            <div 
                              className={`w-full ${chartMetric === 'revenue' ? 'bg-amber-500/80 group-hover:bg-amber-400' : 'bg-sky-500/80 group-hover:bg-sky-400'} rounded-t-md transition-all duration-300`} 
                              style={{ height: `${pct}%` }}
                            ></div>
                            {/* Tooltip */}
                            <div className="opacity-0 group-hover:opacity-100 absolute -top-10 bg-slate-800 text-white text-xs px-2 py-1.5 rounded-md pointer-events-none whitespace-nowrap z-10 transition-opacity shadow-lg shadow-black/50 border border-slate-700">
                              <span className="block font-bold">{chartMetric === 'revenue' ? `₹${val.toFixed(2)}` : `${val} Orders`}</span>
                              <span className="text-[10px] text-slate-400">{label}</span>
                            </div>
                          </div>
                          <span className="text-[10px] text-slate-500 mt-2 truncate w-full text-center">{label}</span>
                        </div>
                      );
                    })}
                  </div>
                )}
              </CardContent>
            </Card>

            <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
              {/* Live Order Activity */}
              <Card className="flex flex-col">
                <CardHeader className="flex flex-row items-center justify-between pb-4">
                  <div>
                    <CardTitle className="flex items-center gap-2">
                      <ListOrdered className="w-5 h-5 text-amber-500" />
                      Live Order Activity
                    </CardTitle>
                    <CardDescription>Recent orders from your customers</CardDescription>
                  </div>
                  <button 
                    onClick={() => navigate('/orders')}
                    className="text-xs font-bold text-amber-500 hover:text-amber-400 transition-colors"
                  >
                    View all orders
                  </button>
                </CardHeader>
                <CardContent className="flex-1">
                  {loading ? (
                    <div className="py-8 text-center text-slate-500 text-sm">Loading recent orders...</div>
                  ) : recentOrders.length === 0 ? (
                    <div className="py-8 text-center text-slate-500 text-sm">No orders today.</div>
                  ) : (
                    <div className="space-y-3">
                      {recentOrders.map(order => (
                        <div key={order.id} className="flex justify-between items-center p-3 sm:p-4 bg-slate-900/40 rounded-xl border border-slate-800 hover:border-slate-700 transition-colors">
                          <div className="flex flex-col min-w-0">
                            <div className="flex items-center gap-2">
                              <span className="font-bold text-slate-200">#{order.orderNumber}</span>
                              <span className="text-[11px] text-slate-500">{formatDate(order.createdAtUtc)}</span>
                            </div>
                            <span className="text-xs text-slate-400 mt-0.5 truncate max-w-[150px] sm:max-w-[200px]">
                              {order.items.map(i => `${i.quantity}x ${i.itemName}`).join(', ')}
                            </span>
                          </div>
                          <div className="flex flex-col items-end gap-1.5 shrink-0 pl-2">
                            <span className="font-bold text-slate-100">₹{order.total.toFixed(2)}</span>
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
                    onClick={() => navigate('/menu/stock')}
                    className="text-xs font-bold text-amber-500 hover:text-amber-400 transition-colors"
                  >
                    View stock
                  </button>
                </CardHeader>
                <CardContent className="flex-1">
                  {loading ? (
                    <div className="py-8 text-center text-slate-500 text-sm">Checking inventory...</div>
                  ) : inventoryAlerts.length === 0 ? (
                    <div className="py-12 flex flex-col items-center justify-center text-slate-500">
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
                          <div key={item.id} className="flex justify-between items-center p-3 sm:p-4 bg-slate-900/40 rounded-xl border border-slate-800">
                            <div className="flex items-center gap-3">
                              {item.image ? (
                                <img src={item.image} alt={item.name} className="w-10 h-10 rounded-lg object-cover border border-slate-700" />
                              ) : (
                                <div className="w-10 h-10 rounded-lg bg-slate-800 flex items-center justify-center text-slate-500 border border-slate-700 shrink-0">
                                  <Utensils className="w-5 h-5" />
                                </div>
                              )}
                              <div className="flex flex-col">
                                <span className="font-semibold text-slate-200">{item.name}</span>
                                <span className="text-[11px] text-slate-500">Threshold: {item.lowStockThreshold}</span>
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

            <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
              {/* Top Selling Items */}
              <Card className="lg:col-span-2 flex flex-col">
                <CardHeader className="flex flex-row items-center justify-between pb-4">
                  <div>
                    <CardTitle className="flex items-center gap-2">
                      <TrendingUp className="w-5 h-5 text-amber-500" />
                      Top Selling Items
                    </CardTitle>
                    <CardDescription>Based on your selected chart period</CardDescription>
                  </div>
                  <button 
                    onClick={() => navigate('/reports')}
                    className="text-xs font-bold text-amber-500 hover:text-amber-400 transition-colors"
                  >
                    View reports
                  </button>
                </CardHeader>
                <CardContent className="flex-1">
                  {loading ? (
                    <div className="py-8 text-center text-slate-500 text-sm">Loading top items...</div>
                  ) : topSelling.length === 0 ? (
                    <div className="py-8 text-center text-slate-500 text-sm">No items sold in this period.</div>
                  ) : (
                    <div className="overflow-x-auto">
                      <table className="w-full text-sm text-left">
                        <thead className="text-[11px] uppercase text-slate-500 border-b border-slate-800">
                          <tr>
                            <th className="px-4 py-3 font-semibold">Rank</th>
                            <th className="px-4 py-3 font-semibold">Item</th>
                            <th className="px-4 py-3 font-semibold text-right">Quantity Sold</th>
                            <th className="px-4 py-3 font-semibold text-right">Revenue</th>
                          </tr>
                        </thead>
                        <tbody>
                          {topSelling.map((item, idx) => (
                            <tr key={idx} className="border-b border-slate-800/50 hover:bg-slate-900/30 transition-colors">
                              <td className="px-4 py-3">
                                <span className={`w-6 h-6 rounded-full flex items-center justify-center text-xs font-bold ${
                                  idx === 0 ? 'bg-amber-500/20 text-amber-500' :
                                  idx === 1 ? 'bg-slate-300/20 text-slate-300' :
                                  idx === 2 ? 'bg-orange-600/20 text-orange-500' :
                                  'bg-slate-800 text-slate-400'
                                }`}>
                                  {idx + 1}
                                </span>
                              </td>
                              <td className="px-4 py-3 font-medium text-slate-200">{item.itemName}</td>
                              <td className="px-4 py-3 text-right font-medium text-slate-300">{item.quantity}</td>
                              <td className="px-4 py-3 text-right font-bold text-slate-100">₹{item.totalSales.toFixed(2)}</td>
                            </tr>
                          ))}
                        </tbody>
                      </table>
                    </div>
                  )}
                </CardContent>
              </Card>

              {/* Quick Operations */}
              <Card className="flex flex-col">
                <CardHeader>
                  <CardTitle>Quick Operations</CardTitle>
                  <CardDescription>Fast access to daily workflows</CardDescription>
                </CardHeader>
                <CardContent className="flex-1 flex flex-col gap-3">
                  <button
                    onClick={() => navigate('/scanner')}
                    className="w-full p-4 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-400 hover:to-amber-500 text-slate-950 font-bold rounded-xl text-sm flex items-center justify-between shadow-lg shadow-amber-500/10 transition-all active:scale-[0.98]"
                  >
                    <div className="flex items-center gap-3">
                      <QrCode className="w-5 h-5" />
                      <span>Collection Scanner</span>
                    </div>
                    <ArrowRight className="w-4 h-4" />
                  </button>

                  <button
                    onClick={() => navigate('/orders')}
                    className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 hover:border-slate-700 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
                  >
                    <div className="flex items-center gap-3">
                      <ListOrdered className="w-4 h-4 text-amber-500" />
                      <span>Orders</span>
                    </div>
                    <ArrowRight className="w-4 h-4 text-slate-500" />
                  </button>

                  <button
                    onClick={() => navigate('/menu')}
                    className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 hover:border-slate-700 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
                  >
                    <div className="flex items-center gap-3">
                      <Utensils className="w-4 h-4 text-amber-500" />
                      <span>Menu Management</span>
                    </div>
                    <ArrowRight className="w-4 h-4 text-slate-500" />
                  </button>

                  <button
                    onClick={() => navigate('/menu/stock')}
                    className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 hover:border-slate-700 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
                  >
                    <div className="flex items-center gap-3">
                      <Package className="w-4 h-4 text-amber-500" />
                      <span>Stock Availability</span>
                    </div>
                    <ArrowRight className="w-4 h-4 text-slate-500" />
                  </button>

                  <button
                    onClick={() => navigate('/reports')}
                    className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 hover:border-slate-700 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between transition-all"
                  >
                    <div className="flex items-center gap-3">
                      <FileText className="w-4 h-4 text-amber-500" />
                      <span>Reports</span>
                    </div>
                    <ArrowRight className="w-4 h-4 text-slate-500" />
                  </button>
                </CardContent>
              </Card>
            </div>
          </>
        )}
      </div>
    </AppShell>
  );
};
