import React, { useState, useEffect } from 'react';
import { useAuth } from '../../auth/hooks/useAuth';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary, PlatformDashboardSummary } from '../../../services/api/adminApi';
import {
  ShoppingBag,
  IndianRupee,
  Utensils,
  Building2,
  TrendingUp,
  Clock,
  ArrowRight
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
  const [reports, setReports] = useState<ReportsSummary | null>(null);
  const [platformStats, setPlatformStats] = useState<PlatformDashboardSummary | null>(null);
  const [menuCount, setMenuCount] = useState<number>(0);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const loadStats = async () => {
      try {
        if (user && user.role === 'PlatformAdmin') {
          const res = await adminApi.getPlatformDashboardSummary();
          if (res.succeeded && res.data) {
            setPlatformStats(res.data);
          }
        } else {
          const today = new Date();
          const start = new Date();
          start.setDate(today.getDate() - 7);

          const [repRes, menuRes] = await Promise.all([
            adminApi.getReportsSummary(start.toISOString().split('T')[0], today.toISOString().split('T')[0]),
            adminApi.getItems()
          ]);

          if (repRes.succeeded && repRes.data) {
            setReports(repRes.data);
          }
          if (menuRes.succeeded && menuRes.data) {
            setMenuCount(menuRes.data.length);
          }
        }
      } catch (err) {
        console.error('Failed to load dashboard statistics', err);
      } finally {
        setLoading(false);
      }
    };

    loadStats();
  }, [user, navigate]);

  return (
    <AppShell title="Dashboard">
      <div className="space-y-6">
        {/* Welcome Banner */}
        <div className="bg-gradient-to-r from-amber-500/10 via-slate-900 to-slate-900 border border-amber-500/20 rounded-2xl p-6 sm:p-8 flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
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
              Welcome back, {user?.name || 'User'}!
            </h1>
            <p className="text-sm text-slate-400 mt-1 max-w-xl">
              {user?.role === 'PlatformAdmin' 
                ? 'Tablo Platform Dashboard. Monitor SaaS metrics, revenue, and active restaurants across the network.'
                : 'Tablo Management Dashboard. Monitor daily orders, revenue, menu availability, and sales summaries in real-time.'}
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
        {/* Real-time KPI Cards */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-6">
          <Card className="hover:border-amber-500/35 transition-all">
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Weekly Revenue</span>
              <div className="p-2 bg-amber-500/10 rounded-lg text-amber-400">
                <IndianRupee className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : `₹${(reports?.totalRevenue ?? 0).toFixed(2)}`}
              </div>
              <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                <TrendingUp className="w-3 h-3 text-emerald-400" /> Past 7 days sales
              </p>
            </CardContent>
          </Card>

          <Card className="hover:border-sky-500/35 transition-all">
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Pending Orders</span>
              <div className="p-2 bg-sky-500/10 rounded-lg text-sky-400">
                <Clock className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : reports?.pendingOrders ?? 0}
              </div>
              <p className="text-xs text-slate-500 mt-1">
                Awaiting counter collection
              </p>
            </CardContent>
          </Card>

          <Card className="hover:border-emerald-500/35 transition-all">
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Completed Orders</span>
              <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
                <ShoppingBag className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : reports?.completedOrders ?? 0}
              </div>
              <p className="text-xs text-slate-500 mt-1">
                Completed handovers
              </p>
            </CardContent>
          </Card>

          <Card className="hover:border-purple-500/35 transition-all">
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Active Menu Items</span>
              <div className="p-2 bg-purple-500/10 rounded-lg text-purple-400">
                <Utensils className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : menuCount}
              </div>
              <p className="text-xs text-slate-500 mt-1">
                Available in food catalog
              </p>
            </CardContent>
          </Card>
        </div>

        {/* Popular Items & Quick Shortcuts */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          <Card className="md:col-span-2">
            <CardHeader>
              <div>
                <CardTitle>Top Selling Items This Week</CardTitle>
                <CardDescription>Popular food choices by order quantities</CardDescription>
              </div>
            </CardHeader>
            <CardContent>
              {loading ? (
                <p className="text-sm text-slate-500 py-4">Loading top items...</p>
              ) : !reports?.popularItems || reports.popularItems.length === 0 ? (
                <p className="text-sm text-slate-500 py-4">No order items recorded yet.</p>
              ) : (
                <div className="space-y-3.5">
                  {reports.popularItems.map((item, idx) => (
                    <div key={idx} className="flex justify-between items-center p-3 bg-slate-900/60 rounded-xl border border-slate-800 text-sm">
                      <div className="flex items-center gap-3">
                        <span className="w-6 h-6 rounded-lg bg-amber-500/10 text-amber-400 flex items-center justify-center font-bold text-xs">
                          {idx + 1}
                        </span>
                        <span className="font-semibold text-slate-200">{item.itemName}</span>
                      </div>
                      <div className="flex items-center gap-4">
                        <span className="text-xs text-slate-400">{item.quantity} orders</span>
                        <span className="font-bold text-slate-100">₹{item.totalSales.toFixed(2)}</span>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          {/* Quick Actions Shortcuts */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Counter Operations</CardTitle>
                <CardDescription>Quick links to daily counter modules</CardDescription>
              </div>
            </CardHeader>
            <CardContent className="space-y-3">
              <button
                onClick={() => navigate('/scanner')}
                className="w-full p-3.5 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-600 hover:to-amber-700 text-slate-950 font-bold rounded-xl text-sm flex items-center justify-between shadow-lg shadow-amber-500/10 cursor-pointer transition-all"
              >
                <span>Launch Barcode Scanner</span>
                <ArrowRight className="w-4 h-4" />
              </button>

              <button
                onClick={() => navigate('/orders')}
                className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between cursor-pointer transition-all"
              >
                <span>View Live Orders Queue</span>
                <ArrowRight className="w-4 h-4 text-slate-400" />
              </button>

              <button
                onClick={() => navigate('/stock')}
                className="w-full p-3.5 bg-slate-900 hover:bg-slate-800 border border-slate-800 text-slate-200 font-semibold rounded-xl text-sm flex items-center justify-between cursor-pointer transition-all"
              >
                <span>Stock & Availability Grid</span>
                <ArrowRight className="w-4 h-4 text-slate-400" />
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
