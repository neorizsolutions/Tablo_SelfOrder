import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformDashboardSummary, AccessStatus } from '../../../services/api';
import type { PlatformDashboardSummary } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { Building2, ShoppingBag, DollarSign, XCircle } from 'lucide-react';

export const PlatformDashboardPage: React.FC = () => {
  const [summary, setSummary] = useState<PlatformDashboardSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    loadSummary();
  }, []);

  const loadSummary = async () => {
    try {
      setLoading(true);
      const res = await fetchPlatformDashboardSummary();
      if (res.succeeded && res.data) {
        setSummary(res.data);
      } else {
        setError('Failed to load dashboard data.');
      }
    } catch (err) { console.error(err);
      setError('An error occurred while fetching dashboard data.');
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <AppShell>
        <div className="flex justify-center items-center min-h-[400px]">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-green-600"></div>
        </div>
      </AppShell>
    );
  }

  if (error || !summary) {
    return (
      <AppShell>
        <div className="flex justify-center items-center min-h-[400px] p-6">
          <div className="p-4 bg-red-50 text-red-600 rounded-xl border border-red-200 font-medium text-sm max-w-md w-full text-center shadow-sm">
            {error || 'Dashboard data unavailable.'}
          </div>
        </div>
      </AppShell>
    );
  }

  return (
    <AppShell>
      <div className="space-y-8 select-none max-w-7xl mx-auto pb-10">
        <div className="mb-8">
          <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">Platform Overview</h1>
          <p className="text-gray-500 text-sm mt-2 font-medium">Monitor restaurants, orders and platform activity across TABLO.</p>
        </div>

        {/* KPIs */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6">
          
          <Card className="border border-gray-100 shadow-sm hover:shadow-md transition-shadow duration-200">
            <CardContent className="p-6">
              <div className="flex items-start justify-between">
                <div>
                  <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Total Revenue</p>
                  <div className="flex items-baseline gap-2">
                    <p className="text-3xl font-bold text-gray-900">₹{(summary.totalRevenue ?? 0).toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</p>
                  </div>
                  <p className="text-[11px] font-medium text-gray-400 mt-2">Lifetime paid volume</p>
                </div>
                <div className="p-3 bg-indigo-50 text-indigo-600 rounded-xl border border-indigo-100">
                  <DollarSign className="w-5 h-5" />
                </div>
              </div>
            </CardContent>
          </Card>

          <Card className="border border-gray-100 shadow-sm hover:shadow-md transition-shadow duration-200">
            <CardContent className="p-6">
              <div className="flex items-start justify-between">
                <div>
                  <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Today's Revenue</p>
                  <div className="flex items-baseline gap-2">
                    <p className="text-3xl font-bold text-gray-900">₹{(summary.todayRevenue ?? 0).toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</p>
                  </div>
                  <p className="text-[11px] font-medium text-gray-400 mt-2">Today's paid volume</p>
                </div>
                <div className="p-3 bg-emerald-50 text-emerald-600 rounded-xl border border-emerald-100">
                  <DollarSign className="w-5 h-5" />
                </div>
              </div>
            </CardContent>
          </Card>

          <Card className="border border-gray-100 shadow-sm hover:shadow-md transition-shadow duration-200">
            <CardContent className="p-6">
              <div className="flex items-start justify-between">
                <div>
                  <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Total Orders</p>
                  <div className="flex items-baseline gap-2">
                    <p className="text-3xl font-bold text-gray-900">{(summary.totalOrdersCount ?? 0).toLocaleString('en-IN')}</p>
                  </div>
                  <p className="text-[11px] font-medium text-gray-400 mt-2">Lifetime valid orders</p>
                </div>
                <div className="p-3 bg-blue-50 text-blue-600 rounded-xl border border-blue-100">
                  <ShoppingBag className="w-5 h-5" />
                </div>
              </div>
            </CardContent>
          </Card>

          <Card className="border border-gray-100 shadow-sm hover:shadow-md transition-shadow duration-200">
            <CardContent className="p-6">
              <div className="flex items-start justify-between">
                <div>
                  <p className="text-xs font-semibold text-gray-500 uppercase tracking-wider mb-2">Restaurants</p>
                  <div className="flex items-baseline gap-2">
                    <p className="text-3xl font-bold text-gray-900">{summary.totalRestaurants}</p>
                    <span className="text-[11px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-md flex items-center gap-1 border border-emerald-100">
                      {summary.activeRestaurants} active
                    </span>
                  </div>
                  <p className="text-[11px] font-medium text-gray-400 mt-2">Total registered</p>
                </div>
                <div className="p-3 bg-gray-50 text-gray-600 rounded-xl border border-gray-200">
                  <Building2 className="w-5 h-5" />
                </div>
              </div>
            </CardContent>
          </Card>

        </div>

        <div className="grid grid-cols-1 lg:grid-cols-2 gap-8">
          {/* Recent Restaurants */}
          <Card className="border border-gray-100 shadow-sm">
            <CardHeader className="border-b border-gray-50 bg-gray-50/50 pb-4">
              <CardTitle className="text-sm font-semibold text-gray-800">Recent Restaurants</CardTitle>
            </CardHeader>
            <CardContent className="p-0">
              {summary.recentRestaurants.length === 0 ? (
                <div className="p-8 text-center">
                  <p className="text-sm text-gray-500 font-medium">No restaurants found.</p>
                </div>
              ) : (
                <div className="divide-y divide-gray-50">
                  {summary.recentRestaurants.map(r => (
                    <div key={r.id} className="p-4 hover:bg-gray-50/80 transition-colors flex justify-between items-center group">
                      <div className="flex items-center gap-4">
                        <div className="w-10 h-10 rounded-full bg-gradient-to-br from-indigo-50 to-purple-50 flex items-center justify-center text-indigo-700 font-bold text-sm shrink-0 border border-indigo-100">
                          {r.name.substring(0, 2).toUpperCase()}
                        </div>
                        <div>
                          <p className="font-semibold text-gray-900 text-sm group-hover:text-indigo-600 transition-colors">{r.name}</p>
                          <p className="text-xs text-gray-500 font-medium mt-0.5">{r.ownerUsername}</p>
                        </div>
                      </div>
                      <div className="text-right flex flex-col items-end gap-2">
                        <div className="flex gap-2">
                          <Badge variant={r.isActive ? 'emerald' : 'slate'} size="sm">
                            {r.isActive ? 'ACTIVE' : 'DISABLED'}
                          </Badge>
                          {r.accessStatus === AccessStatus.Blocked && (
                            <Badge variant="rose" size="sm" className="flex items-center gap-1">
                              <XCircle className="w-3 h-3" /> BLOCKED
                            </Badge>
                          )}
                        </div>
                        <p className="text-[11px] font-medium text-gray-400">{new Date(r.createdAtUtc).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}</p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          {/* Recent Orders */}
          <Card className="border border-gray-100 shadow-sm">
            <CardHeader className="border-b border-gray-50 bg-gray-50/50 pb-4">
              <CardTitle className="text-sm font-semibold text-gray-800">Recent Paid Orders</CardTitle>
            </CardHeader>
            <CardContent className="p-0">
              {summary.recentOrders.length === 0 ? (
                <div className="p-8 text-center">
                  <p className="text-sm text-gray-500 font-medium">No recent paid orders.</p>
                </div>
              ) : (
                <div className="divide-y divide-gray-50">
                  {summary.recentOrders.map(o => (
                    <div key={o.id} className="p-4 hover:bg-gray-50/80 transition-colors flex justify-between items-center">
                      <div className="flex flex-col gap-1.5">
                        <div className="flex items-center gap-2">
                          <span className="font-mono text-[11px] font-bold text-indigo-600 bg-indigo-50 px-1.5 py-0.5 rounded border border-indigo-100">#{o.orderNumber}</span>
                          <span className="font-semibold text-gray-900 text-sm truncate max-w-[180px]" title={o.restaurantName}>{o.restaurantName}</span>
                        </div>
                        <p className="text-sm font-bold text-emerald-600">₹{o.total.toLocaleString('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}</p>
                      </div>
                      <div className="text-right flex flex-col items-end gap-1.5">
                        <Badge variant={o.status === 'Paid' ? 'green' : 'slate'} size="sm">
                          {o.status}
                        </Badge>
                        <p className="text-[11px] font-medium text-gray-400">{new Date(o.createdAtUtc).toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit' })}</p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </AppShell>
  );
};
