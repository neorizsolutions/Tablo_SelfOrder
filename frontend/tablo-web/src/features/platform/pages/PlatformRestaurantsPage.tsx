import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { fetchPlatformRestaurants, createPlatformRestaurant, AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { PlusCircle, X, Building2 } from 'lucide-react';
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
  const [statusFilter, setStatusFilter] = useState('ALL'); // ALL, ACTIVE, DISABLED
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
    ownerPassword: ''
  });

  useEffect(() => {
    // Add a small debounce for search query
    const delayDebounceFn = setTimeout(() => {
      loadRestaurants();
    }, 300);
    return () => clearTimeout(delayDebounceFn);
  }, [page, pageSize, searchQuery, statusFilter, sortBy, sortDirection]);

  // When filters change, reset to page 1
  useEffect(() => {
    setPage(1);
  }, [searchQuery, statusFilter, sortBy, sortDirection, pageSize]);

  const loadRestaurants = async () => {
    try {
      setLoading(true);
      const isActive = statusFilter === 'ALL' ? undefined : statusFilter === 'ACTIVE';
      const res = await fetchPlatformRestaurants(page, pageSize, searchQuery, isActive, sortBy, sortDirection);
      if (res.succeeded && res.data) {
        let fetchedItems = res.data.items || [];
        
        // Client-side fallback for payment filter since SA-1 didn't implement backend payment filtering for restaurants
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
  };

  const handleAddSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setSaving(true);
    setError(null);
    try {
      const res = await createPlatformRestaurant(addForm);
      if (res.succeeded) {
        setShowAddModal(false);
        setAddForm({ restaurantName: '', ownerUsername: '', ownerEmail: '', ownerPassword: '' });
        loadRestaurants();
      } else {
        setError(res.message || 'Failed to create restaurant');
      }
    } catch (err) {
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
      <div className="space-y-6">
        <div className="flex justify-between items-center">
          <h1 className="text-2xl font-bold text-gray-900">Manage Restaurants</h1>
          <Button className="bg-purple-600 hover:bg-purple-700" onClick={() => { setError(null); setShowAddModal(true); }}>
            <PlusCircle className="w-4 h-4 mr-2" />
            Add Restaurant
          </Button>
        </div>

        {/* Filters */}
        <div className="bg-gray-50 p-4 border border-gray-200 rounded-2xl flex flex-col md:flex-row gap-4 select-none">
          <Input 
            placeholder="Search by restaurant or owner email..." 
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="bg-gray-50 text-gray-900 border-gray-200 w-full md:w-64"
          />
          <div className="flex gap-2 items-center text-xs">
            <span className="text-gray-400 font-bold uppercase mr-2">Status</span>
            {['ALL', 'ACTIVE', 'DISABLED'].map(f => (
              <button 
                key={f}
                onClick={() => setStatusFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${statusFilter === f ? 'bg-purple-600 text-white' : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'}`}
              >
                {f}
              </button>
            ))}
          </div>
          <div className="flex gap-2 items-center text-xs">
            <span className="text-gray-400 font-bold uppercase mr-2">Payment</span>
            {['ALL', 'CONFIGURED', 'NOT_CONFIGURED'].map(f => (
              <button 
                key={f}
                onClick={() => setPaymentFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${paymentFilter === f ? 'bg-purple-600 text-white' : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'}`}
              >
                {f === 'NOT_CONFIGURED' ? 'NOT CONFIGURED' : f}
              </button>
            ))}
          </div>
        </div>

        <Card>
          <CardHeader>
            <CardTitle>All Tenants</CardTitle>
          </CardHeader>
          <CardContent>
            {loading ? (
              <div>Loading...</div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead className="text-xs text-gray-500 bg-gray-50 uppercase">
                    <tr>
                      <th className="px-4 py-3">Restaurant Name</th>
                      <th className="px-4 py-3">Owner Email</th>
                      <th className="px-4 py-3">Status</th>
                      <th className="px-4 py-3">Payment Configured</th>
                      <th className="px-4 py-3">Created At</th>
                      <th className="px-4 py-3">Actions</th>
                    </tr>
                  </thead>
                  <tbody>
                    {items.map((r) => (
                      <tr key={r.id} className="border-b">
                        <td className="px-4 py-3 font-medium">{r.name}</td>
                        <td className="px-4 py-3 text-gray-500">{r.ownerEmail}</td>
                        <td className="px-4 py-3">
                          <div className="flex flex-col gap-1 items-start">
                            <span className={`px-2 py-1 rounded-full text-xs font-medium ${r.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                              {r.isActive ? 'Active' : 'Disabled'}
                            </span>
                            {r.accessStatus === AccessStatus.Blocked && (
                              <span className="px-2 py-1 rounded-full text-xs font-medium bg-orange-100 text-orange-700">
                                Blocked
                              </span>
                            )}
                          </div>
                        </td>
                        <td className="px-4 py-3">
                          {r.hasPaymentConfigured ? (
                            <span className="text-green-600 font-medium">Yes</span>
                          ) : (
                            <span className="text-gray-400">No</span>
                          )}
                        </td>
                        <td className="px-4 py-3 text-gray-500">
                          {new Date(r.createdAtUtc).toLocaleDateString()}
                        </td>
                        <td className="px-4 py-3">
                          <Button variant="outline" size="sm" onClick={() => openManageModal(r)}>Manage</Button>
                        </td>
                      </tr>
                    ))}
                    {items.length === 0 && (
                      <tr>
                        <td colSpan={6} className="px-4 py-8 text-center text-gray-500">
                          No restaurants found.
                        </td>
                      </tr>
                    )}
                  </tbody>
                </table>
              </div>
            )}
            
            {/* Pagination Controls */}
            {!loading && totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-gray-200 bg-white px-4 py-3 sm:px-6 mt-4 rounded-b-xl">
                <div className="hidden sm:flex sm:flex-1 sm:items-center sm:justify-between">
                  <div>
                    <p className="text-sm text-gray-700">
                      Showing <span className="font-medium">{(page - 1) * pageSize + 1}</span> to <span className="font-medium">{Math.min(page * pageSize, totalCount)}</span> of{' '}
                      <span className="font-medium">{totalCount}</span> results
                    </p>
                  </div>
                  <div>
                    <nav className="isolate inline-flex -space-x-px rounded-md shadow-sm" aria-label="Pagination">
                      <button
                        onClick={() => setPage(p => Math.max(1, p - 1))}
                        disabled={page === 1}
                        className="relative inline-flex items-center rounded-l-md px-2 py-2 text-gray-400 ring-1 ring-inset ring-gray-300 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50"
                      >
                        <span className="sr-only">Previous</span>
                        &larr;
                      </button>
                      <span className="relative inline-flex items-center px-4 py-2 text-sm font-semibold text-gray-900 ring-1 ring-inset ring-gray-300 focus:outline-offset-0">
                        {page} / {totalPages}
                      </span>
                      <button
                        onClick={() => setPage(p => Math.min(totalPages, p + 1))}
                        disabled={page === totalPages}
                        className="relative inline-flex items-center rounded-r-md px-2 py-2 text-gray-400 ring-1 ring-inset ring-gray-300 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50"
                      >
                        <span className="sr-only">Next</span>
                        &rarr;
                      </button>
                    </nav>
                  </div>
                </div>
              </div>
            )}
          </CardContent>
        </Card>

        {showAddModal && (
          <div className="fixed inset-0 bg-gray-50/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-white border border-gray-200 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl">
              <button
                onClick={() => setShowAddModal(false)}
                className="absolute top-4 right-4 text-gray-500 hover:text-gray-900 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
              <form onSubmit={handleAddSubmit} className="p-6 space-y-4">
                <h3 className="text-base font-bold text-gray-900 flex items-center gap-2">
                  <Building2 className="w-5 h-5 text-purple-500" /> Create Restaurant Tenant
                </h3>
                {error && (
                  <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-3 rounded-xl text-xs font-semibold">
                    {error}
                  </div>
                )}
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Restaurant Name</label>
                  <Input
                    required
                    value={addForm.restaurantName}
                    onChange={e => setAddForm({...addForm, restaurantName: e.target.value})}
                    placeholder="Tablo Demo Café"
                    className="w-full bg-gray-50 text-gray-900 border-gray-200"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Owner Username</label>
                  <Input
                    required
                    value={addForm.ownerUsername}
                    onChange={e => setAddForm({...addForm, ownerUsername: e.target.value})}
                    placeholder="demoowner"
                    className="w-full bg-gray-50 text-gray-900 border-gray-200"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Owner Email</label>
                  <Input
                    type="email"
                    required
                    value={addForm.ownerEmail}
                    onChange={e => setAddForm({...addForm, ownerEmail: e.target.value})}
                    placeholder="owner@tablodemo.com"
                    className="w-full bg-gray-50 text-gray-900 border-gray-200"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Owner Password</label>
                  <PasswordInput
                    required
                    value={addForm.ownerPassword}
                    onChange={e => setAddForm({...addForm, ownerPassword: e.target.value})}
                    placeholder="••••••••"
                    className="w-full bg-gray-50 text-gray-900 border-gray-200"
                  />
                </div>
                <button
                  type="submit"
                  disabled={saving}
                  className="w-full py-2.5 bg-gradient-to-r from-purple-500 to-purple-600 text-white font-bold rounded-xl text-sm transition-all cursor-pointer mt-2"
                >
                  {saving ? 'Creating...' : 'Create Tenant'}
                </button>
              </form>
            </div>
          </div>
        )}



      </div>
    </AppShell>
  );
};
