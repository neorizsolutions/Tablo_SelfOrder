import React, { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformRestaurantById, updatePlatformRestaurant, updateOwnerStatus, blockRestaurantAccess, restoreRestaurantAccess } from '../../../services/api';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { Badge } from '../../../components/ui/Badge';
import { ArrowLeft, Building2, User, Activity, Edit2, ShieldAlert, XCircle } from 'lucide-react';
import { Input } from '../../../components/ui/Input';

export const PlatformRestaurantProfilePage: React.FC = () => {
  const { id } = useParams<{ id: string }>();
  const navigate = useNavigate();
  const [restaurant, setRestaurant] = useState<PlatformRestaurantResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Edit Modal State
  const [showEditModal, setShowEditModal] = useState(false);
  const [editForm, setEditForm] = useState<any>(null);
  const [saving, setSaving] = useState(false);

  // Lifecycle State
  const [showDeactivateConfirm, setShowDeactivateConfirm] = useState(false);
  const [showBlockConfirm, setShowBlockConfirm] = useState(false);

  // Owner State
  const [showOwnerConfirm, setShowOwnerConfirm] = useState(false);

  const loadData = React.useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const res = await fetchPlatformRestaurantById(id!);
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
      } else {
        setError(res.message || 'Failed to load restaurant details');
      }
    } catch (err) { console.error(err);
      console.error(err);
      setError('An error occurred while loading');
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    if (id) {
      loadData();
    }
  }, [id, loadData]);



  const openEditModal = () => {
    if (!restaurant) return;
    setEditForm({
      name: restaurant.name,
      address: restaurant.address || '',
      phone: restaurant.phone || '',
      logo: restaurant.logo || '',
      isActive: restaurant.isActive
    });
    setShowEditModal(true);
  };

  const handleEditSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      const res = await updatePlatformRestaurant(restaurant.id, editForm);
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
        setShowEditModal(false);
      } else {
        alert(res.message || 'Update failed');
      }
    } catch (err) { console.error(err);
      console.error(err);
      alert('An error occurred');
    } finally {
      setSaving(false);
    }
  };

  const toggleLifecycle = async () => {
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      const payload = {
        name: restaurant.name,
        address: restaurant.address,
        phone: restaurant.phone,
        logo: restaurant.logo,
        isActive: !restaurant.isActive
      };
      const res = await updatePlatformRestaurant(restaurant.id, payload);
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
        setShowDeactivateConfirm(false);
      } else {
        alert(res.message || 'Update failed');
      }
    } catch (err) { console.error(err);
      console.error(err);
      alert('An error occurred');
    } finally {
      setSaving(false);
    }
  };

  const toggleOwnerStatus = async () => {
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      const res = await updateOwnerStatus(restaurant.id, !restaurant.ownerIsActive);
      if (res.succeeded) {
        await loadData();
        setShowOwnerConfirm(false);
      } else {
        alert(res.message || 'Failed to update owner status');
      }
    } catch (err) { console.error(err);
      console.error(err);
      alert('An error occurred');
    } finally {
      setSaving(false);
    }
  };

  const toggleAccessStatus = async () => {
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      const res = restaurant.accessStatus === AccessStatus.Blocked 
        ? await restoreRestaurantAccess(restaurant.id)
        : await blockRestaurantAccess(restaurant.id);
        
      if (res.succeeded) {
        await loadData();
        setShowBlockConfirm(false);
      } else {
        alert(res.message || 'Failed to update access status');
      }
    } catch (err) { console.error(err);
      console.error(err);
      alert('An error occurred');
    } finally {
      setSaving(false);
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

  if (error || !restaurant) {
    return (
      <AppShell>
        <div className="flex flex-col items-center justify-center min-h-[400px] text-center p-8">
          <div className="w-16 h-16 bg-red-50 rounded-full flex items-center justify-center mb-4 border border-red-100">
            <ShieldAlert className="w-8 h-8 text-red-500" />
          </div>
          <h3 className="text-sm font-bold text-gray-900 mb-1">{error || 'Restaurant not found'}</h3>
          <p className="text-sm text-gray-500 max-w-sm mb-6">The requested restaurant profile could not be loaded.</p>
          <Button variant="outline" onClick={() => navigate('/platform/restaurants')}>Back to Restaurants</Button>
        </div>
      </AppShell>
    );
  }

  return (
    <AppShell>
      <div className="space-y-6 select-none max-w-5xl mx-auto pb-10">
        {/* Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-8">
          <div className="flex items-center gap-4">
            <button onClick={() => navigate('/platform/restaurants')} className="p-2 bg-white border border-gray-200 rounded-full hover:bg-gray-50 text-gray-500 transition-colors cursor-pointer shrink-0">
              <ArrowLeft className="w-5 h-5" />
            </button>
            <div>
              <div className="flex items-center gap-3">
                <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">{restaurant.name}</h1>
                <Badge variant={restaurant.isActive ? 'emerald' : 'slate'} size="sm">{restaurant.isActive ? 'ACTIVE' : 'DISABLED'}</Badge>
                {restaurant.accessStatus === AccessStatus.Blocked && (
                  <Badge variant="rose" size="sm" className="flex items-center gap-1"><XCircle className="w-3 h-3" /> BLOCKED</Badge>
                )}
              </div>
              <p className="text-gray-500 text-sm mt-1 font-medium">ID: <span className="font-mono text-xs text-gray-400">{restaurant.id}</span></p>
            </div>
          </div>
          <Button variant="outline" onClick={openEditModal} className="shrink-0 bg-white">
            <Edit2 className="w-4 h-4 mr-2" />
            Edit Info
          </Button>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <div className="space-y-6">
            {/* Restaurant Overview Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="flex flex-row justify-between items-center pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <Building2 className="w-4 h-4 text-green-600" />
                  Restaurant Information
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-4">
                <div className="grid grid-cols-1 md:grid-cols-2 gap-y-4 gap-x-8">
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Name</div>
                    <div className="text-sm font-semibold text-gray-900">{restaurant.name}</div>
                  </div>
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Created On</div>
                    <div className="text-sm text-gray-700">{new Date(restaurant.createdAtUtc).toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' })}</div>
                  </div>
                  <div className="md:col-span-2 pt-2 border-t border-gray-50"></div>
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Address</div>
                    <div className="text-sm text-gray-700">{restaurant.address || '—'}</div>
                  </div>
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Phone</div>
                    <div className="text-sm text-gray-700">{restaurant.phone || '—'}</div>
                  </div>
                </div>
              </CardContent>
            </Card>

            {/* Owner Information Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="flex flex-row justify-between items-center pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <User className="w-4 h-4 text-blue-500" />
                  Owner Account
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-5">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-y-4 gap-x-8">
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Username</div>
                    <div className="text-sm font-semibold text-gray-900">{restaurant.ownerUsername}</div>
                  </div>
                  <div>
                    <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider mb-1">Email Address</div>
                    <div className="text-sm text-gray-700">{restaurant.ownerEmail}</div>
                  </div>
                </div>
                
                <div className="pt-4 border-t border-gray-50">
                  <div className="flex items-center justify-between">
                    <div>
                      <div className="text-sm font-bold text-gray-800">Account Status</div>
                      <div className="text-xs text-gray-500 mt-1">Controls the owner's ability to log in.</div>
                    </div>
                    <Badge variant={restaurant.ownerIsActive ? 'emerald' : 'slate'} size="sm">
                      {restaurant.ownerIsActive ? 'ACTIVE' : 'DEACTIVATED'}
                    </Badge>
                  </div>
                  <div className="mt-4">
                    {showOwnerConfirm ? (
                      <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl">
                        <p className="text-sm font-bold text-orange-800 mb-3">
                          Are you sure you want to {restaurant.ownerIsActive ? 'deactivate' : 'activate'} this owner account?
                        </p>
                        <div className="flex gap-2">
                          <Button variant="outline" size="sm" onClick={() => setShowOwnerConfirm(false)}>Cancel</Button>
                          <Button size="sm" className="bg-orange-600 hover:bg-orange-700 text-white" onClick={toggleOwnerStatus} disabled={saving}>
                            {saving ? 'Processing...' : 'Confirm'}
                          </Button>
                        </div>
                      </div>
                    ) : (
                      <Button variant="outline" size="sm" className={`w-full ${restaurant.ownerIsActive ? 'text-red-600 hover:bg-red-50 border-red-200' : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'}`} onClick={() => setShowOwnerConfirm(true)}>
                        {restaurant.ownerIsActive ? 'Deactivate Owner Account' : 'Activate Owner Account'}
                      </Button>
                    )}
                  </div>
                </div>
              </CardContent>
            </Card>
          </div>

          <div className="space-y-6">
            {/* Configuration Health Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <Activity className="w-4 h-4 text-indigo-500" />
                  Configuration Health
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5">
                <div className="grid grid-cols-2 gap-4">
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-sm flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-2">Payment</div>
                    {restaurant.hasPaymentConfigured ? (
                      <div className="text-sm font-bold text-emerald-600 flex items-center gap-1">✓ Configured</div>
                    ) : (
                      <div className="text-sm font-bold text-rose-500">Missing</div>
                    )}
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-sm flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-2">Logo</div>
                    {restaurant.logo ? (
                      <div className="text-sm font-bold text-emerald-600 flex items-center gap-1">✓ Present</div>
                    ) : (
                      <div className="text-sm font-bold text-gray-400">Missing</div>
                    )}
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-sm flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Menu Items</div>
                    <div className="text-2xl text-gray-900 font-extrabold">{restaurant.menuItemsCount}</div>
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-sm flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Total Orders</div>
                    <div className="text-2xl text-gray-900 font-extrabold">{restaurant.ordersCount}</div>
                  </div>
                </div>
              </CardContent>
            </Card>

            {/* Tenant Lifecycle Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <ShieldAlert className="w-4 h-4 text-orange-500" />
                  Tenant Lifecycle
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-4">
                <div className="text-sm text-gray-600 leading-relaxed">
                  Modifying the lifecycle state affects the restaurant's operational availability. Disabling a tenant restricts public access and order processing, but underlying data is preserved safely.
                </div>
                {showDeactivateConfirm ? (
                  <div className="bg-rose-50 border border-rose-200 p-4 rounded-xl">
                    <p className="text-sm font-bold text-rose-800 mb-3">
                      Are you sure you want to {restaurant.isActive ? 'disable' : 'activate'} this restaurant tenant?
                    </p>
                    <div className="flex gap-2">
                      <Button variant="outline" size="sm" onClick={() => setShowDeactivateConfirm(false)}>Cancel</Button>
                      <Button size="sm" className="bg-rose-600 hover:bg-rose-700 text-white" onClick={toggleLifecycle} disabled={saving}>
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button 
                    variant="outline"
                    className={`w-full font-bold ${restaurant.isActive ? 'text-rose-600 hover:bg-rose-50 border-rose-200' : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'}`}
                    onClick={() => setShowDeactivateConfirm(true)}
                  >
                    {restaurant.isActive ? 'Disable Tenant' : 'Enable Tenant'}
                  </Button>
                )}
              </CardContent>
            </Card>

            {/* Access Control Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <ShieldAlert className="w-4 h-4 text-rose-600" />
                  Platform Access
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-4">
                <div className="text-sm text-gray-600 leading-relaxed">
                  Blocking access prevents the restaurant from using the platform entirely. Use this for administrative enforcement.
                </div>
                {showBlockConfirm ? (
                  <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl">
                    <p className="text-sm font-bold text-orange-800 mb-3">
                      Are you sure you want to {restaurant.accessStatus === AccessStatus.Blocked ? 'restore' : 'block'} access for this restaurant?
                    </p>
                    <div className="flex gap-2">
                      <Button variant="outline" size="sm" onClick={() => setShowBlockConfirm(false)}>Cancel</Button>
                      <Button size="sm" className="bg-orange-600 hover:bg-orange-700 text-white" onClick={toggleAccessStatus} disabled={saving}>
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button 
                    variant="primary"
                    className={`w-full font-bold ${restaurant.accessStatus === AccessStatus.Blocked ? 'bg-emerald-600 hover:bg-emerald-700' : 'bg-rose-600 hover:bg-rose-700'}`}
                    onClick={() => setShowBlockConfirm(true)}
                  >
                    {restaurant.accessStatus === AccessStatus.Blocked ? 'Restore Access' : 'Block Access'}
                  </Button>
                )}
              </CardContent>
            </Card>
          </div>
        </div>

        {/* Edit Modal */}
        {showEditModal && editForm && (
          <div className="fixed inset-0 bg-gray-900/50 backdrop-blur-sm flex items-center justify-center z-50 p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-lg overflow-hidden">
              <div className="p-6 border-b border-gray-100 flex justify-between items-center bg-gray-50">
                <h2 className="text-lg font-bold text-gray-900">Edit Restaurant Profile</h2>
                <button onClick={() => setShowEditModal(false)} className="text-gray-400 hover:text-gray-900">✕</button>
              </div>
              <form onSubmit={handleEditSubmit} className="p-6 space-y-4">
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Restaurant Name</label>
                  <Input required value={editForm.name} onChange={e => setEditForm({...editForm, name: e.target.value})} className="bg-gray-50" />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Address</label>
                  <Input value={editForm.address} onChange={e => setEditForm({...editForm, address: e.target.value})} className="bg-gray-50" />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Phone</label>
                  <Input value={editForm.phone} onChange={e => setEditForm({...editForm, phone: e.target.value})} className="bg-gray-50" />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Logo URL</label>
                  <Input value={editForm.logo} onChange={e => setEditForm({...editForm, logo: e.target.value})} className="bg-gray-50" />
                </div>
                <div className="pt-4 flex justify-end gap-3">
                  <Button type="button" variant="outline" onClick={() => setShowEditModal(false)}>Cancel</Button>
                  <Button type="submit" variant="primary" disabled={saving}>
                    {saving ? 'Saving...' : 'Save Changes'}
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
