import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformDashboardSummary, AccessStatus } from '../../../services/api';
import type { PlatformDashboardSummary } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { XCircle } from 'lucide-react';
import { useRestaurantOperations } from '../restaurantOperations';
import { getBusinessRecords, inr, utcToday, type BusinessRecord } from '../businessApi';

import { Link, useNavigate } from 'react-router-dom';

export const PlatformDashboardPage: React.FC = () => {
  const navigate = useNavigate();
  const [summary, setSummary] = useState<PlatformDashboardSummary | null>(null);
  const { entries, error: operationsError } = useRestaurantOperations();
  const [business, setBusiness] = useState<BusinessRecord[] | null>(null);
  const [businessError, setBusinessError] = useState(false);
  const [billingAttempt, setBillingAttempt] = useState(0);
  const today = utcToday();

  useEffect(() => {
    let active = true;
    void getBusinessRecords().then(result => {
      if (!result.succeeded || !result.data) throw new Error();
      if (active) setBusiness(result.data);
    }).catch(() => { if (active) setBusinessError(true); });
    return () => { active = false; };
  }, [billingAttempt]);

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
      console.error(err);
      setError('An error occurred while fetching dashboard data.');
    } finally {
      setLoading(false);
    }
  };

  if (loading) {
    return (
      <AppShell>
        <div className="flex justify-center items-center min-h-[400px]">
          <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-emerald-600"></div>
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
          <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">Super Admin Overview</h1>
          <p className="text-gray-500 text-sm mt-2 font-medium">Monitor restaurant access across Tablo.</p>
        </div>

        {operationsError && <p role="alert" className="text-sm text-red-700">Setup and renewal counts could not be loaded.</p>}
        {businessError && <p role="alert" className="text-sm text-red-700">Subscription payments could not be loaded. <button type="button" className="underline" onClick={() => { setBusinessError(false); setBillingAttempt(attempt => attempt + 1); }}>Retry</button></p>}
        <div className="grid grid-cols-2 gap-4 lg:grid-cols-3">
          {[
            { label: 'Restaurants', value: summary.totalRestaurants, path: '/platform/restaurants' },
            { label: 'Active restaurants', value: summary.activeRestaurants, path: '/platform/restaurants' },
            { label: 'Blocked restaurants', value: summary.blockedRestaurants ?? 0, path: '/platform/attention' },
            { label: 'Needs attention', value: entries?.filter(entry => entry.reasons.length > 0).length, path: '/platform/attention' },
            { label: 'Due within 30 days', value: entries?.filter(entry => entry.days >= 0 && entry.days <= 30).length, path: '/platform/renewals?status=upcoming' },
            { label: 'Overdue renewals', value: entries?.filter(entry => entry.days < 0).length, path: '/platform/renewals?status=overdue' },
            { label: 'Annual subscription fees', value: entries && inr.format(entries.reduce((total, entry) => total + (entry.restaurant.annualSubscriptionAmount ?? 0), 0)), path: '/platform/business-reports' },
            { label: 'Subscription payments this month', value: business && inr.format(business.filter(entry => entry.kind === 'payment' && entry.date.startsWith(today.slice(0, 7))).reduce((sum, entry) => sum + (entry.amount ?? 0), 0)), path: '/platform/business-reports' },
          ].map(({ label, value, path }) => (
            <Link key={label} to={path} className="rounded-xl border border-gray-200 bg-white p-5 hover:border-emerald-500">
              <p className="text-sm font-medium text-gray-600">{label}</p>
              <p className="mt-2 text-3xl font-bold">{value ?? '—'}</p>
            </Link>
          ))}
        </div>
        {/* Recent Activity Sections */}
        <div className="grid grid-cols-1 gap-8">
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
                    <div
                      key={r.id}
                      onClick={() => navigate(`/platform/restaurants/${r.id}`)}
                      className="p-4 hover:bg-gray-50/80 transition-colors flex justify-between items-center group cursor-pointer"
                    >
                      <div className="flex items-center gap-4">
                        <div className="w-10 h-10 rounded-full bg-linear-to-br from-indigo-50 to-purple-50 flex items-center justify-center text-indigo-700 font-bold text-sm shrink-0 border border-indigo-100">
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
                            <Badge variant="rose" size="sm" className="flex items-center gap-1 font-bold">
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

        </div>
      </div>
    </AppShell>
  );
};
