import React, { useEffect, useState, useCallback } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { fetchPlatformRestaurants, createPlatformRestaurant, AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { Badge } from '../../../components/ui/Badge';
import { PlusCircle, Building2, Search } from 'lucide-react';
import { Input } from '../../../components/ui/Input';
import { PasswordInput } from '../../../components/ui/PasswordInput';
import { useNavigate } from 'react-router-dom';

export const PlatformRestaurantsPage: React.FC = () => {
  const navigate = useNavigate();
  const [items, setItems] = useState<PlatformRestaurantResponse[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [loading, setLoading] = useState(true);

  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL'); // ALL, ACTIVE, DISABLED, BLOCKED
  const [paymentFilter, setPaymentFilter] = useState('ALL'); // ALL, CONFIGURED, NOT_CONFIGURED
  const sortBy = 'createdAt';
  const sortDirection = 'desc';

  const [showAddModal, setShowAddModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [addForm, setAddForm] = useState({
    restaurantName: '',
    ownerUsername: '',
    ownerEmail: '',
    ownerPassword: '', annualSubscriptionAmount: ''
  });

  const loadRestaurants = useCallback(async () => {
    try {
      setLoading(true);
      let isActive: boolean | undefined = undefined;
      let accessStatus: AccessStatus | undefined = undefined;

      if (statusFilter === 'ACTIVE') {
        isActive = true;
      } else if (statusFilter === 'DISABLED') {
        isActive = false;
      } else if (statusFilter === 'BLOCKED') {
        accessStatus = AccessStatus.Blocked;
      }

      const res = await fetchPlatformRestaurants(
        page,
        pageSize,
        searchQuery,
        isActive,
        sortBy,
        sortDirection,
        accessStatus
      );

      if (res.succeeded && res.data) {
        let fetchedItems = res.data.items || [];
        
        // Client-side fallback for payment filter
        if (paymentFilter !== 'ALL') {
           fetchedItems = fetchedItems.filter(r => paymentFilter === 'CONFIGURED' ? r.hasPaymentConfigured : !r.hasPaymentConfigured);
        }

        setItems(fetchedItems);
        setTotalCount(res.data.totalCount);
        setTotalPages(res.data.totalPages);
      }
    } catch (err) {
      console.error(err);
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, searchQuery, statusFilter, paymentFilter, sortBy, sortDirection]);

  useEffect(() => {
    const delayDebounceFn = setTimeout(() => {
      loadRestaurants();
    }, 300);
    return () => clearTimeout(delayDebounceFn);
  }, [loadRestaurants]);

  const handleAddSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setSaving(true);
    setError(null);
    try {
      const res = await createPlatformRestaurant({ ...addForm, annualSubscriptionAmount: Number(addForm.annualSubscriptionAmount) });
      if (res.succeeded) {
        setShowAddModal(false);
        setAddForm({ restaurantName: '', ownerUsername: '', ownerEmail: '', ownerPassword: '', annualSubscriptionAmount: '' });
        loadRestaurants();
      } else {
        setError(res.message || 'Failed to create restaurant');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred');
    } finally {
      setSaving(false);
    }
  };

  const openManageModal = (restaurant: PlatformRestaurantResponse) => {
    navigate(`/platform/restaurants/${restaurant.id}`);
  };


  return (
    <AppShell>
      <div className="space-y-8 select-none max-w-7xl mx-auto pb-10">
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-8">
          <div>
            <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">Restaurant Directory</h1>
            <p className="text-gray-500 text-sm mt-2 font-medium">
              Manage restaurants, operational plan entitlements, and platform access across TABLO.
            </p>
          </div>
          <Button variant="primary" onClick={() => { setError(null); setShowAddModal(true); }}>
            <PlusCircle className="w-4 h-4 mr-2" />
            Add Restaurant
          </Button>
        </div>

        {/* Filters Panel */}
        <div className="bg-white p-4 border border-gray-200 rounded-2xl shadow-xs space-y-3">
          <div className="flex flex-col lg:flex-row gap-4 items-start lg:items-center justify-between">
            <div className="relative w-full lg:w-96">
              <Search className="w-4 h-4 absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
              <Input 
                placeholder="Search by restaurant name, owner, or email..." 
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="pl-9 bg-gray-50 text-gray-900 border-gray-200 w-full text-xs font-medium"
              />
            </div>
            
            <div className="flex flex-wrap gap-2 items-center w-full lg:w-auto">
              {/* Status Filter */}
              <div className="flex gap-1 items-center bg-gray-50 p-1 rounded-xl border border-gray-200">
                {[
                  { key: 'ALL', label: 'ALL STATUS' },
                  { key: 'ACTIVE', label: 'ACTIVE' },
                  { key: 'DISABLED', label: 'DISABLED' },
                  { key: 'BLOCKED', label: 'BLOCKED' },
                ].map(f => (
                  <button 
                    key={f.key}
                    onClick={() => { setStatusFilter(f.key); setPage(1); }}
                    className={`px-2.5 py-1.5 rounded-lg text-[10px] font-bold transition-all uppercase tracking-wider cursor-pointer ${
                      statusFilter === f.key
                        ? 'bg-white text-gray-900 shadow-2xs border border-gray-200'
                        : 'text-gray-500 hover:text-gray-800'
                    }`}
                  >
                    {f.label}
                  </button>
                ))}
              </div>

              {/* Payment Filter */}
              <div className="flex gap-1 items-center bg-gray-50 p-1 rounded-xl border border-gray-200">
                {[
                  { key: 'ALL', label: 'ALL' },
                  { key: 'CONFIGURED', label: 'PAYMENT' },
                  { key: 'NOT_CONFIGURED', label: 'NO PAYMENT' },
                ].map(f => (
                  <button 
                    key={f.key}
                    onClick={() => { setPaymentFilter(f.key); setPage(1); }}
                    className={`px-2.5 py-1.5 rounded-lg text-[10px] font-bold transition-all uppercase tracking-wider cursor-pointer ${
                      paymentFilter === f.key
                        ? 'bg-white text-gray-900 shadow-2xs border border-gray-200'
                        : 'text-gray-500 hover:text-gray-800'
                    }`}
                  >
                    {f.label}
                  </button>
                ))}
              </div>
            </div>
          </div>

        </div>

        {/* Restaurants Directory Table Card */}
        <Card className="border-gray-200 shadow-sm overflow-hidden">
          <CardHeader className="border-b border-gray-100 bg-gray-50/50 pb-4">
            <CardTitle className="text-sm font-bold text-gray-800">
              Registered Restaurants ({totalCount})
            </CardTitle>
          </CardHeader>
          <CardContent className="p-0">
            {loading ? (
              <div className="flex justify-center items-center min-h-[300px]">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-emerald-600"></div>
              </div>
            ) : items.length === 0 ? (
              <div className="flex flex-col items-center justify-center min-h-[280px] text-center p-8">
                <div className="w-14 h-14 bg-gray-50 rounded-2xl flex items-center justify-center mb-3 border border-gray-100">
                  <Building2 className="w-7 h-7 text-gray-400" />
                </div>
                <h3 className="text-sm font-bold text-gray-900 mb-1">No restaurants match your filters</h3>
                <p className="text-xs text-gray-500 max-w-sm">
                  Try adjusting your search query, status toggle, or subscription expiry filter.
                </p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left whitespace-nowrap">
                  <thead className="text-[10px] font-extrabold text-gray-400 bg-gray-50/80 uppercase tracking-wider border-b border-gray-100">
                    <tr>
                      <th className="px-6 py-4">Restaurant</th>
                      <th className="px-6 py-4">Status</th>
                      <th className="px-6 py-4">Payment</th>
                      <th className="px-6 py-4">Created</th>
                      <th className="px-6 py-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-100">
                    {items.map((r) => (
                      <tr key={r.id} className="hover:bg-gray-50/60 transition-colors group">
                        <td className="px-6 py-4">
                          <div className="flex items-center gap-3.5">
                            <div className="w-9 h-9 rounded-xl bg-linear-to-br from-emerald-50 to-teal-50 flex items-center justify-center text-emerald-800 font-extrabold text-xs shrink-0 border border-emerald-100">
                              {r.name.substring(0, 2).toUpperCase()}
                            </div>
                            <div>
                              <p className="font-bold text-gray-900 text-sm">{r.name}</p>
                              <p className="text-xs text-gray-500 font-medium">{r.ownerEmail}</p>
                            </div>
                          </div>
                        </td>
                        <td className="px-6 py-4"><Badge variant={r.accessStatus === AccessStatus.Blocked ? "rose" : "slate"}>{r.accessStatus === AccessStatus.Blocked ? "Blocked" : r.isActive ? "Active" : "Disabled"}</Badge></td>
                        <td className="px-6 py-4">
                          {r.hasPaymentConfigured ? (
                            <span className="text-xs font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-md border border-emerald-200">
                              Configured
                            </span>
                          ) : (
                            <span className="text-xs font-semibold text-gray-400">Not configured</span>
                          )}
                        </td>
                        <td className="px-6 py-4 text-xs font-medium text-gray-500">
                          {new Date(r.createdAtUtc).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}
                        </td>
                        <td className="px-6 py-4 text-right">
                          <Button variant="outline" size="sm" onClick={() => openManageModal(r)} className="font-semibold text-xs">
                            Manage
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            
            {/* Pagination Controls */}
            {!loading && totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-gray-100 bg-gray-50/40 px-6 py-4">
                <div className="hidden sm:flex sm:flex-1 sm:items-center sm:justify-between">
                  <div>
                    <p className="text-xs text-gray-500 font-medium">
                      Showing <span className="font-bold text-gray-900">{(page - 1) * pageSize + 1}</span> to <span className="font-bold text-gray-900">{Math.min(page * pageSize, totalCount)}</span> of{' '}
                      <span className="font-bold text-gray-900">{totalCount}</span> results
                    </p>
                  </div>
                  <div>
                    <nav className="isolate inline-flex -space-x-px rounded-lg shadow-2xs" aria-label="Pagination">
                      <button
                        onClick={() => setPage(p => Math.max(1, p - 1))}
                        disabled={page === 1}
                        className="relative inline-flex items-center rounded-l-lg px-3 py-1.5 text-gray-500 ring-1 ring-inset ring-gray-200 hover:bg-gray-50 disabled:opacity-40 transition-colors text-xs font-bold"
                      >
                        Previous
                      </button>
                      <span className="relative inline-flex items-center px-3.5 py-1.5 text-xs font-bold text-gray-700 ring-1 ring-inset ring-gray-200 bg-white">
                        {page} / {totalPages}
                      </span>
                      <button
                        onClick={() => setPage(p => Math.min(totalPages, p + 1))}
                        disabled={page === totalPages}
                        className="relative inline-flex items-center rounded-r-lg px-3 py-1.5 text-gray-500 ring-1 ring-inset ring-gray-200 hover:bg-gray-50 disabled:opacity-40 transition-colors text-xs font-bold"
                      >
                        Next
                      </button>
                    </nav>
                  </div>
                </div>
              </div>
            )}
          </CardContent>
        </Card>

        {/* Add Restaurant Modal */}
        {showAddModal && (
          <div className="fixed inset-0 bg-gray-900/50 backdrop-blur-xs flex items-center justify-center z-50 p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-md overflow-hidden">
              <div className="p-6 border-b border-gray-100 flex justify-between items-center bg-gray-50">
                <h2 className="text-lg font-bold text-gray-900">Add New Restaurant</h2>
                <button onClick={() => setShowAddModal(false)} className="text-gray-400 hover:text-gray-900 font-bold">
                  ✕
                </button>
              </div>
              <form onSubmit={handleAddSubmit} className="p-6 space-y-4">
                {error && (
                  <div className="p-3 bg-rose-50 border border-rose-200 text-rose-700 rounded-xl text-xs font-medium">
                    {error}
                  </div>
                )}
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-600 uppercase">Restaurant Name</label>
                  <Input
                    required
                    value={addForm.restaurantName}
                    onChange={e => setAddForm({ ...addForm, restaurantName: e.target.value })}
                    className="bg-gray-50 text-xs"
                    placeholder="e.g. Chai & Samosa Co."
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-600 uppercase">Owner Username</label>
                  <Input
                    required
                    value={addForm.ownerUsername}
                    onChange={e => setAddForm({ ...addForm, ownerUsername: e.target.value })}
                    className="bg-gray-50 text-xs"
                    placeholder="e.g. rahul_admin"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-600 uppercase">Owner Email</label>
                  <Input
                    type="email"
                    required
                    value={addForm.ownerEmail}
                    onChange={e => setAddForm({ ...addForm, ownerEmail: e.target.value })}
                    className="bg-gray-50 text-xs"
                    placeholder="e.g. rahul@example.com"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-600 uppercase">Initial Password</label>
                  <PasswordInput
                    required
                    value={addForm.ownerPassword}
                    onChange={e => setAddForm({ ...addForm, ownerPassword: e.target.value })}
                    className="bg-gray-50 text-xs"
                    placeholder="Min 8 characters"
                  />
                </div>
                <label className="grid gap-1 text-sm font-medium">Annual subscription fee (INR)
                  <input className="rounded-lg border px-3 py-2" type="number" min="0.01" max="9999999999.99" step="0.01" required
                    value={addForm.annualSubscriptionAmount}
                    onChange={event => setAddForm({ ...addForm, annualSubscriptionAmount: event.target.value })} />
                </label>
                <div className="pt-4 flex justify-end gap-3 border-t border-gray-100">
                  <Button type="button" variant="outline" onClick={() => setShowAddModal(false)}>
                    Cancel
                  </Button>
                  <Button type="submit" variant="primary" disabled={saving} className="font-bold">
                    {saving ? 'Creating...' : 'Create Restaurant'}
                  </Button>
                </div>
              </form>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
};
