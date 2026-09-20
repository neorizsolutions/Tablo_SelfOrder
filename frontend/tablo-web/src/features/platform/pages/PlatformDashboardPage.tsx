import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformDashboardSummary, AccessStatus } from '../../../services/api';
import type { PlatformDashboardSummary } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Building2, ShoppingBag, DollarSign, Activity } from 'lucide-react';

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
    } catch (err) {
      setError('An error occurred while fetching dashboard data.');
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <AppShell>
        <div className="flex justify-center items-center h-64">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-purple-600"></div>
        </div>
      </AppShell>
    );
  }

  if (error || !summary) {
    return (
      <AppShell>
        <div className="p-4 bg-red-50 text-red-600 rounded-lg border border-red-200">
          {error || 'Dashboard data unavailable.'}
        </div>
      </AppShell>
    );
  }

  return (
    <AppShell>
      <div className="space-y-6 select-none">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Platform Overview</h1>
          <p className="text-gray-500 text-sm mt-1">Monitor all restaurants and orders across the Tablo network.</p>
        </div>

        {/* KPIs */}
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
          <Card>
            <CardContent className="p-6 flex items-center gap-4">
              <div className="p-3 bg-purple-100 text-purple-600 rounded-xl">
                <Building2 className="w-6 h-6" />
              </div>
              <div>
                <p className="text-sm font-semibold text-gray-500 uppercase tracking-wider">Restaurants</p>
                <div className="flex items-end gap-2">
                  <p className="text-2xl font-bold text-gray-900">{summary.totalRestaurants}</p>
                  <span className="text-xs text-green-600 font-semibold mb-1">{summary.activeRestaurants} active</span>
                </div>
              </div>
            </CardContent>
          </Card>
          
          <Card>
            <CardContent className="p-6 flex items-center gap-4">
              <div className="p-3 bg-blue-100 text-blue-600 rounded-xl">
                <ShoppingBag className="w-6 h-6" />
              </div>
              <div>
                <p className="text-sm font-semibold text-gray-500 uppercase tracking-wider">Today's Orders</p>
                <div className="flex items-end gap-2">
                  <p className="text-2xl font-bold text-gray-900">{summary.todayPaidOrdersCount}</p>
                </div>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardContent className="p-6 flex items-center gap-4">
              <div className="p-3 bg-emerald-100 text-emerald-600 rounded-xl">
                <DollarSign className="w-6 h-6" />
              </div>
              <div>
                <p className="text-sm font-semibold text-gray-500 uppercase tracking-wider">Today's Revenue</p>
                <div className="flex items-end gap-2">
                  <p className="text-2xl font-bold text-gray-900">₹{summary.todayRevenue.toFixed(2)}</p>
                </div>
              </div>
            </CardContent>
          </Card>

          <Card>
            <CardContent className="p-6 flex items-center gap-4">
              <div className="p-3 bg-amber-100 text-amber-600 rounded-xl">
                <Activity className="w-6 h-6" />
              </div>
              <div>
                <p className="text-sm font-semibold text-gray-500 uppercase tracking-wider">Total Volume</p>
                <div className="flex flex-col">
                  <p className="text-xl font-bold text-gray-900">{summary.totalOrdersCount} <span className="text-sm font-medium text-gray-500">orders</span></p>
                  <p className="text-xl font-bold text-gray-900">₹{summary.totalRevenue.toFixed(2)} <span className="text-sm font-medium text-gray-500">rev</span></p>
                </div>
              </div>
            </CardContent>
          </Card>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          {/* Recent Restaurants */}
          <Card>
            <CardHeader>
              <CardTitle>Recent Restaurants</CardTitle>
            </CardHeader>
            <CardContent>
              {summary.recentRestaurants.length === 0 ? (
                <p className="text-sm text-gray-500">No restaurants found.</p>
              ) : (
                <div className="divide-y divide-gray-100">
                  {summary.recentRestaurants.map(r => (
                    <div key={r.id} className="py-3 flex justify-between items-center">
                      <div>
                        <p className="font-semibold text-gray-900">{r.name}</p>
                        <p className="text-xs text-gray-500">{r.ownerUsername}</p>
                      </div>
                      <div className="text-right">
                        <div className="flex flex-col gap-1 items-end">
                          <span className={`px-2 py-1 rounded-full text-[10px] font-bold ${r.isActive ? 'bg-green-100 text-green-700' : 'bg-gray-100 text-gray-600'}`}>
                            {r.isActive ? 'ACTIVE' : 'DISABLED'}
                          </span>
                          {r.accessStatus === AccessStatus.Blocked && (
                            <span className="px-2 py-1 rounded-full text-xs font-medium bg-orange-100 text-orange-700">
                              BLOCKED
                            </span>
                          )}
                        </div>
                        <p className="text-[10px] text-gray-400 mt-1">{new Date(r.createdAtUtc).toLocaleDateString()}</p>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          {/* Recent Orders */}
          <Card>
            <CardHeader>
              <CardTitle>Recent Paid Orders</CardTitle>
            </CardHeader>
            <CardContent>
              {summary.recentOrders.length === 0 ? (
                <p className="text-sm text-gray-500">No recent paid orders.</p>
              ) : (
                <div className="divide-y divide-gray-100">
                  {summary.recentOrders.map(o => (
                    <div key={o.id} className="py-3 flex justify-between items-center">
                      <div>
                        <div className="flex items-center gap-2">
                          <span className="font-bold font-mono text-xs text-gray-500">#{o.orderNumber}</span>
                          <span className="font-semibold text-gray-900">{o.restaurantName}</span>
                        </div>
                        <p className="text-xs font-semibold text-emerald-600 mt-0.5">₹{o.total.toFixed(2)}</p>
                      </div>
                      <div className="text-right">
                        <p className="text-[10px] font-bold text-gray-500 uppercase">{o.status}</p>
                        <p className="text-[10px] text-gray-400 mt-0.5">{new Date(o.createdAtUtc).toLocaleString()}</p>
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
