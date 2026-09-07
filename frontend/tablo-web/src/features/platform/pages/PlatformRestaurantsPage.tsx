import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { fetchPlatformRestaurants, createPlatformRestaurant, updatePlatformRestaurant } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { PlusCircle, X, Building2 } from 'lucide-react';
import { Input } from '../../../components/ui/Input';
import { PasswordInput } from '../../../components/ui/PasswordInput';

export const PlatformRestaurantsPage: React.FC = () => {
  const [restaurants, setRestaurants] = useState<PlatformRestaurantResponse[]>([]);
  const [loading, setLoading] = useState(true);

  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('ALL'); // ALL, ACTIVE, DISABLED
  const [paymentFilter, setPaymentFilter] = useState('ALL'); // ALL, CONFIGURED, NOT_CONFIGURED

  const [showAddModal, setShowAddModal] = useState(false);
  const [showManageModal, setShowManageModal] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const [addForm, setAddForm] = useState({
    restaurantName: '',
    ownerUsername: '',
    ownerEmail: '',
    ownerPassword: ''
  });

  const [manageForm, setManageForm] = useState<any>(null);

  useEffect(() => {
    loadRestaurants();
  }, []);

  const loadRestaurants = async () => {
    try {
      setLoading(true);
      const res = await fetchPlatformRestaurants();
      if (res.succeeded) {
        setRestaurants(res.data || []);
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
      console.error(err);
    } finally {
      setSaving(false);
    }
  };

  const openManageModal = (restaurant: PlatformRestaurantResponse) => {
    setManageForm({
      id: restaurant.id,
      name: restaurant.name,
      address: restaurant.address || '',
      phone: restaurant.phone || '',
      logo: restaurant.logo || '',
      isActive: restaurant.isActive,
      ownerEmail: restaurant.ownerEmail,
      ownerUsername: restaurant.ownerUsername,
      hasPaymentConfigured: restaurant.hasPaymentConfigured,
      createdAtUtc: restaurant.createdAtUtc
    });
    setError(null);
    setShowManageModal(true);
  };

  const handleManageSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setSaving(true);
    setError(null);
    try {
      const res = await updatePlatformRestaurant(manageForm.id, manageForm);
      if (res.succeeded) {
        setShowManageModal(false);
        loadRestaurants();
      } else {
        setError(res.message || 'Failed to update restaurant');
      }
    } catch (err) {
      setError('An error occurred');
      console.error(err);
    } finally {
      setSaving(false);
    }
  };

  const filteredRestaurants = restaurants.filter(r => {
    const matchesSearch = r.name.toLowerCase().includes(searchQuery.toLowerCase()) || 
                          r.ownerEmail.toLowerCase().includes(searchQuery.toLowerCase());
    const matchesStatus = statusFilter === 'ALL' ? true : statusFilter === 'ACTIVE' ? r.isActive : !r.isActive;
    const matchesPayment = paymentFilter === 'ALL' ? true : paymentFilter === 'CONFIGURED' ? r.hasPaymentConfigured : !r.hasPaymentConfigured;
    
    return matchesSearch && matchesStatus && matchesPayment;
  });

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
        <div className="bg-slate-900/60 p-4 border border-slate-800 rounded-2xl flex flex-col md:flex-row gap-4 select-none">
          <Input 
            placeholder="Search by restaurant or owner email..." 
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="bg-slate-950 text-slate-200 border-slate-800 w-full md:w-64"
          />
          <div className="flex gap-2 items-center text-xs">
            <span className="text-slate-500 font-bold uppercase mr-2">Status</span>
            {['ALL', 'ACTIVE', 'DISABLED'].map(f => (
              <button 
                key={f}
                onClick={() => setStatusFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${statusFilter === f ? 'bg-purple-600 text-white' : 'bg-slate-950 text-slate-400 hover:text-slate-200 border border-slate-800'}`}
              >
                {f}
              </button>
            ))}
          </div>
          <div className="flex gap-2 items-center text-xs">
            <span className="text-slate-500 font-bold uppercase mr-2">Payment</span>
            {['ALL', 'CONFIGURED', 'NOT_CONFIGURED'].map(f => (
              <button 
                key={f}
                onClick={() => setPaymentFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${paymentFilter === f ? 'bg-purple-600 text-white' : 'bg-slate-950 text-slate-400 hover:text-slate-200 border border-slate-800'}`}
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
                    {filteredRestaurants.map((r) => (
                      <tr key={r.id} className="border-b">
                        <td className="px-4 py-3 font-medium">{r.name}</td>
                        <td className="px-4 py-3 text-gray-500">{r.ownerEmail}</td>
                        <td className="px-4 py-3">
                          <span className={`px-2 py-1 rounded-full text-xs font-medium ${r.isActive ? 'bg-green-100 text-green-700' : 'bg-red-100 text-red-700'}`}>
                            {r.isActive ? 'Active' : 'Disabled'}
                          </span>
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
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>

        {showAddModal && (
          <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl">
              <button
                onClick={() => setShowAddModal(false)}
                className="absolute top-4 right-4 text-slate-400 hover:text-slate-200 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
              <form onSubmit={handleAddSubmit} className="p-6 space-y-4">
                <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
                  <Building2 className="w-5 h-5 text-purple-500" /> Create Restaurant Tenant
                </h3>
                {error && (
                  <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-3 rounded-xl text-xs font-semibold">
                    {error}
                  </div>
                )}
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Restaurant Name</label>
                  <Input
                    required
                    value={addForm.restaurantName}
                    onChange={e => setAddForm({...addForm, restaurantName: e.target.value})}
                    placeholder="Tablo Demo Café"
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Owner Username</label>
                  <Input
                    required
                    value={addForm.ownerUsername}
                    onChange={e => setAddForm({...addForm, ownerUsername: e.target.value})}
                    placeholder="demoowner"
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Owner Email</label>
                  <Input
                    type="email"
                    required
                    value={addForm.ownerEmail}
                    onChange={e => setAddForm({...addForm, ownerEmail: e.target.value})}
                    placeholder="owner@tablodemo.com"
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Owner Password</label>
                  <PasswordInput
                    required
                    value={addForm.ownerPassword}
                    onChange={e => setAddForm({...addForm, ownerPassword: e.target.value})}
                    placeholder="••••••••"
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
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

        {showManageModal && manageForm && (
          <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl">
              <button
                onClick={() => setShowManageModal(false)}
                className="absolute top-4 right-4 text-slate-400 hover:text-slate-200 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
              <form onSubmit={handleManageSubmit} className="p-6 space-y-4">
                <h3 className="text-base font-bold text-slate-100 flex items-center gap-2">
                  <Building2 className="w-5 h-5 text-purple-500" /> Manage Restaurant
                </h3>
                {error && (
                  <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-3 rounded-xl text-xs font-semibold">
                    {error}
                  </div>
                )}
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Restaurant Name</label>
                  <Input
                    required
                    value={manageForm.name}
                    onChange={e => setManageForm({...manageForm, name: e.target.value})}
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                
                {/* Read-Only Details Grid */}
                <div className="grid grid-cols-2 gap-3 p-3 bg-slate-950 border border-slate-850 rounded-xl text-xs">
                  <div>
                    <span className="block text-slate-500 font-bold mb-1">Owner</span>
                    <span className="text-slate-200">{manageForm.ownerUsername}</span>
                  </div>
                  <div>
                    <span className="block text-slate-500 font-bold mb-1">Owner Email</span>
                    <span className="text-slate-200">{manageForm.ownerEmail}</span>
                  </div>
                  <div>
                    <span className="block text-slate-500 font-bold mb-1">Created Date</span>
                    <span className="text-slate-200">{new Date(manageForm.createdAtUtc).toLocaleDateString()}</span>
                  </div>
                  <div>
                    <span className="block text-slate-500 font-bold mb-1">Payment Configuration</span>
                    {manageForm.hasPaymentConfigured ? (
                      <span className="text-emerald-400 font-semibold">✓ Configured</span>
                    ) : (
                      <span className="text-slate-400">Not Configured</span>
                    )}
                  </div>
                </div>

                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Address (Optional)</label>
                  <Input
                    value={manageForm.address}
                    onChange={e => setManageForm({...manageForm, address: e.target.value})}
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-slate-500">Phone (Optional)</label>
                  <Input
                    value={manageForm.phone}
                    onChange={e => setManageForm({...manageForm, phone: e.target.value})}
                    className="w-full bg-slate-950 text-slate-200 border-slate-850"
                  />
                </div>
                <div className="flex items-center gap-3 mt-4 p-3 bg-slate-950 border border-slate-850 rounded-xl">
                  <input
                    type="checkbox"
                    id="isActiveToggle"
                    checked={manageForm.isActive}
                    onChange={e => setManageForm({...manageForm, isActive: e.target.checked})}
                    className="w-4 h-4 rounded text-purple-500 focus:ring-purple-500 focus:ring-offset-slate-950 bg-slate-900 border-slate-700 cursor-pointer"
                  />
                  <div className="flex flex-col">
                    <label htmlFor="isActiveToggle" className="text-sm font-semibold text-slate-200 cursor-pointer">
                      Tenant Active Status
                    </label>
                    <span className="text-[10px] text-slate-400">If disabled, the public menu and orders will be completely inaccessible.</span>
                  </div>
                </div>
                
                <button
                  type="submit"
                  disabled={saving}
                  className="w-full py-2.5 bg-gradient-to-r from-purple-500 to-purple-600 text-white font-bold rounded-xl text-sm transition-all cursor-pointer mt-2"
                >
                  {saving ? 'Saving...' : 'Save Changes'}
                </button>
              </form>
            </div>
          </div>
        )}

      </div>
    </AppShell>
  );
};
