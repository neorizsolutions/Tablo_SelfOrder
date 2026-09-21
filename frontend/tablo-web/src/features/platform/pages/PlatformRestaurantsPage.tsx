import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { fetchPlatformRestaurants, createPlatformRestaurant, AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { Badge } from '../../../components/ui/Badge';
import { PlusCircle, X, Building2, Search, XCircle } from 'lucide-react';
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
    } catch (err) { console.error(err);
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
    } catch (err) { console.error(err);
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
            <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">Restaurants</h1>
            <p className="text-gray-500 text-sm mt-2 font-medium">Manage restaurants and platform access across TABLO.</p>
          </div>
          <Button variant="primary" onClick={() => { setError(null); setShowAddModal(true); }}>
            <PlusCircle className="w-4 h-4 mr-2" />
            Add Restaurant
          </Button>
        </div>

        {/* Filters */}
        <div className="bg-white p-4 border border-gray-200 rounded-xl flex flex-col md:flex-row gap-4 shadow-sm items-center justify-between">
          <div className="relative w-full md:w-80">
            <Search className="w-4 h-4 absolute left-3 top-1/2 -translate-y-1/2 text-gray-400" />
            <Input 
              placeholder="Search by restaurant or owner..." 
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className="pl-9 bg-gray-50 text-gray-900 border-gray-200 w-full"
            />
          </div>
          
          <div className="flex flex-col sm:flex-row gap-4 items-start sm:items-center w-full md:w-auto">
            <div className="flex gap-1.5 items-center bg-gray-50 p-1 rounded-lg border border-gray-100">
              {['ALL', 'ACTIVE', 'DISABLED'].map(f => (
                <button 
                  key={f}
                  onClick={() => setStatusFilter(f)}
                  className={`px-3 py-1.5 rounded-md text-[11px] font-bold transition-all uppercase tracking-wider ${statusFilter === f ? 'bg-white text-gray-900 shadow-sm border border-gray-200' : 'text-gray-500 hover:text-gray-700'}`}
                >
                  {f}
                </button>
              ))}
            </div>

            <div className="flex gap-1.5 items-center bg-gray-50 p-1 rounded-lg border border-gray-100">
              {['ALL', 'CONFIGURED', 'NOT_CONFIGURED'].map(f => (
                <button 
                  key={f}
                  onClick={() => setPaymentFilter(f)}
                  className={`px-3 py-1.5 rounded-md text-[11px] font-bold transition-all uppercase tracking-wider ${paymentFilter === f ? 'bg-white text-gray-900 shadow-sm border border-gray-200' : 'text-gray-500 hover:text-gray-700'}`}
                >
                  {f === 'NOT_CONFIGURED' ? 'NO PAYMENT' : f === 'CONFIGURED' ? 'PAYMENT' : 'ALL'}
                </button>
              ))}
            </div>
          </div>
        </div>

        <Card className="border-gray-100 shadow-sm">
          <CardHeader className="border-b border-gray-50 bg-gray-50/50 pb-4">
            <CardTitle className="text-sm font-semibold text-gray-800">All Tenants</CardTitle>
          </CardHeader>
          <CardContent className="p-0">
            {loading ? (
              <div className="flex justify-center items-center min-h-[400px]">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-green-600"></div>
              </div>
            ) : items.length === 0 ? (
              <div className="flex flex-col items-center justify-center min-h-[400px] text-center p-8">
                <div className="w-16 h-16 bg-gray-50 rounded-full flex items-center justify-center mb-4 border border-gray-100">
                  <Building2 className="w-8 h-8 text-gray-400" />
                </div>
                <h3 className="text-sm font-bold text-gray-900 mb-1">No restaurants found</h3>
                <p className="text-sm text-gray-500 max-w-sm">Try adjusting your search query or modifying the current active filters to find what you're looking for.</p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left whitespace-nowrap">
                  <thead className="text-[11px] font-bold text-gray-400 bg-gray-50/80 uppercase tracking-wider">
                    <tr>
                      <th className="px-6 py-4">Restaurant</th>
                      <th className="px-6 py-4">Status</th>
                      <th className="px-6 py-4">Payment</th>
                      <th className="px-6 py-4">Created At</th>
                      <th className="px-6 py-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-50">
                    {items.map((r) => (
                      <tr key={r.id} className="hover:bg-gray-50/50 transition-colors group">
                        <td className="px-6 py-4">
                          <div className="flex items-center gap-4">
                            <div className="w-10 h-10 rounded-full bg-gradient-to-br from-green-50 to-emerald-50 flex items-center justify-center text-green-700 font-bold text-sm shrink-0 border border-green-100">
                              {r.name.substring(0, 2).toUpperCase()}
                            </div>
                            <div>
                              <p className="font-semibold text-gray-900 text-sm">{r.name}</p>
                              <p className="text-xs text-gray-500 font-medium mt-0.5">{r.ownerEmail}</p>
                            </div>
                          </div>
                        </td>
                        <td className="px-6 py-4">
                          <div className="flex flex-col gap-1.5 items-start">
                            <Badge variant={r.isActive ? 'emerald' : 'slate'} size="sm">
                              {r.isActive ? 'ACTIVE' : 'DISABLED'}
                            </Badge>
                            {r.accessStatus === AccessStatus.Blocked && (
                              <Badge variant="rose" size="sm" className="flex items-center gap-1">
                                <XCircle className="w-3 h-3" /> BLOCKED
                              </Badge>
                            )}
                          </div>
                        </td>
                        <td className="px-6 py-4">
                          {r.hasPaymentConfigured ? (
                            <span className="text-xs font-bold text-gray-600 bg-gray-100 px-2.5 py-1 rounded-md border border-gray-200">
                              Configured
                            </span>
                          ) : (
                            <span className="text-xs font-bold text-gray-400">Not configured</span>
                          )}
                        </td>
                        <td className="px-6 py-4 text-[13px] font-medium text-gray-500">
                          {new Date(r.createdAtUtc).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}
                        </td>
                        <td className="px-6 py-4 text-right">
                          <Button variant="outline" size="sm" onClick={() => openManageModal(r)} className="opacity-0 group-hover:opacity-100 transition-opacity focus:opacity-100">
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
              <div className="flex items-center justify-between border-t border-gray-100 bg-gray-50/30 px-6 py-4">
                <div className="hidden sm:flex sm:flex-1 sm:items-center sm:justify-between">
                  <div>
                    <p className="text-[13px] text-gray-500 font-medium">
                      Showing <span className="font-bold text-gray-900">{(page - 1) * pageSize + 1}</span> to <span className="font-bold text-gray-900">{Math.min(page * pageSize, totalCount)}</span> of{' '}
                      <span className="font-bold text-gray-900">{totalCount}</span> results
                    </p>
                  </div>
                  <div>
                    <nav className="isolate inline-flex -space-x-px rounded-lg shadow-sm" aria-label="Pagination">
                      <button
                        onClick={() => setPage(p => Math.max(1, p - 1))}
                        disabled={page === 1}
                        className="relative inline-flex items-center rounded-l-lg px-3 py-2 text-gray-400 ring-1 ring-inset ring-gray-200 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50 transition-colors"
                      >
                        <span className="sr-only">Previous</span>
                        &larr;
                      </button>
                      <span className="relative inline-flex items-center px-4 py-2 text-sm font-bold text-gray-700 ring-1 ring-inset ring-gray-200 bg-white focus:outline-offset-0">
                        {page} / {totalPages}
                      </span>
                      <button
                        onClick={() => setPage(p => Math.min(totalPages, p + 1))}
                        disabled={page === totalPages}
                        className="relative inline-flex items-center rounded-r-lg px-3 py-2 text-gray-400 ring-1 ring-inset ring-gray-200 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50 transition-colors"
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
                  <Building2 className="w-5 h-5 text-green-600" /> Create Restaurant Tenant
                </h3>
                {error && (
                  <div className="bg-red-50 border border-red-200 text-red-600 p-3 rounded-xl text-xs font-semibold text-center">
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
                <Button
                  type="submit"
                  variant="primary"
                  disabled={saving}
                  className="w-full mt-4"
                >
                  {saving ? 'Creating...' : 'Create Tenant'}
                </Button>
              </form>
            </div>
          </div>
        )}



      </div>
    </AppShell>
  );
};
