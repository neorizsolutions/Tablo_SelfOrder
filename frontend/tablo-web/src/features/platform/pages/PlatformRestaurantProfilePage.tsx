import React, { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformRestaurantById, updatePlatformRestaurant, updateOwnerStatus, blockRestaurantAccess, restoreRestaurantAccess } from '../../../services/api';
import type { PlatformRestaurantResponse } from '../../../services/api';
import { AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { ArrowLeft, Building2, User, Activity, Edit2, ShieldAlert } from 'lucide-react';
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



  useEffect(() => {
    if (id) {
      loadData();
    }
  }, [id]);

  const loadData = async () => {
    try {
      setLoading(true);
      setError(null);
      const res = await fetchPlatformRestaurantById(id!);
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
      } else {
        setError(res.message || 'Failed to load restaurant details');
      }
    } catch (err) {
      setError('An error occurred while loading');
    } finally {
      setLoading(false);
    }
  };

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
    } catch (err) {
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
    } catch (err) {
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
    } catch (err) {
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
    } catch (err) {
      alert('An error occurred');
    } finally {
      setSaving(false);
    }
  };


  if (loading) {
    return <AppShell><div className="p-8 text-center text-gray-500 font-bold">Loading...</div></AppShell>;
  }

  if (error || !restaurant) {
    return (
      <AppShell>
        <div className="p-8 text-center">
          <p className="text-red-500 font-bold mb-4">{error || 'Restaurant not found'}</p>
          <Button onClick={() => navigate('/platform/restaurants')}>Back to List</Button>
        </div>
      </AppShell>
    );
  }

  return (
    <AppShell>
      <div className="space-y-6">
        {/* Header */}
        <div className="flex items-center gap-4">
          <button onClick={() => navigate('/platform/restaurants')} className="p-2 bg-white border border-gray-200 rounded-full hover:bg-gray-50 text-gray-500 transition-colors cursor-pointer">
            <ArrowLeft className="w-5 h-5" />
          </button>
          <div className="flex-1">
            <h1 className="text-3xl font-bold text-gray-900">{restaurant.name}</h1>
            <p className="text-gray-500 text-sm">Tenant ID: <span className="font-mono text-xs">{restaurant.id}</span></p>
          </div>
          <div>
             <span className={`px-4 py-2 rounded-xl text-sm font-bold uppercase ${restaurant.isActive ? 'bg-emerald-100 text-emerald-700' : 'bg-red-100 text-red-700'}`}>
                {restaurant.isActive ? 'Active Tenant' : 'Disabled Tenant'}
             </span>
          </div>
        </div>

        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          {/* Restaurant Information Card */}
          <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
            <CardHeader className="flex flex-row justify-between items-center pb-2 border-b border-gray-100">
              <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
                <Building2 className="w-5 h-5 text-indigo-500" />
                Restaurant Information
              </CardTitle>
              <Button variant="outline" size="sm" onClick={openEditModal} className="text-indigo-600 border-indigo-200 hover:bg-indigo-50">
                <Edit2 className="w-4 h-4 mr-2" />
                Edit Info
              </Button>
            </CardHeader>
            <CardContent className="pt-4 space-y-4 text-sm">
              <div className="grid grid-cols-3 gap-4">
                <div className="text-gray-500 font-medium">Name</div>
                <div className="col-span-2 text-gray-900 font-semibold">{restaurant.name}</div>
                
                <div className="text-gray-500 font-medium">Created On</div>
                <div className="col-span-2 text-gray-900">{new Date(restaurant.createdAtUtc).toLocaleString()}</div>
                
                <div className="text-gray-500 font-medium">Address</div>
                <div className="col-span-2 text-gray-900">{restaurant.address || '—'}</div>
                
                <div className="text-gray-500 font-medium">Phone</div>
                <div className="col-span-2 text-gray-900">{restaurant.phone || '—'}</div>
                
                <div className="text-gray-500 font-medium">Logo Configured</div>
                <div className="col-span-2">
                  {restaurant.logo ? <span className="text-emerald-600 font-bold">Yes</span> : <span className="text-gray-400">No</span>}
                </div>
              </div>
            </CardContent>
          </Card>

          {/* Owner Information Card */}
          <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
            <CardHeader className="flex flex-row justify-between items-center pb-2 border-b border-gray-100">
              <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
                <User className="w-5 h-5 text-blue-500" />
                Owner Account
              </CardTitle>
            </CardHeader>
            <CardContent className="pt-4 space-y-4 text-sm">
              <div className="grid grid-cols-3 gap-4">
                <div className="text-gray-500 font-medium">Username</div>
                <div className="col-span-2 text-gray-900 font-semibold">{restaurant.ownerUsername}</div>
                
                <div className="text-gray-500 font-medium">Email Address</div>
                <div className="col-span-2 text-gray-900">{restaurant.ownerEmail}</div>
                
                <div className="text-gray-500 font-medium">Account Status</div>
                <div className="col-span-2">
                  <span className={`px-2 py-1 rounded text-xs font-bold uppercase ${restaurant.ownerIsActive ? 'bg-emerald-100 text-emerald-700' : 'bg-red-100 text-red-700'}`}>
                    {restaurant.ownerIsActive ? 'Active' : 'Deactivated'}
                  </span>
                </div>
              </div>

              <div className="pt-4 border-t border-gray-100">
                {showOwnerConfirm ? (
                  <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl">
                    <p className="text-sm font-bold text-orange-800 mb-3">
                      Are you sure you want to {restaurant.ownerIsActive ? 'deactivate' : 'activate'} this owner account?
                    </p>
                    <div className="flex gap-2">
                      <Button variant="outline" onClick={() => setShowOwnerConfirm(false)}>Cancel</Button>
                      <Button className="bg-orange-600 hover:bg-orange-700" onClick={toggleOwnerStatus} disabled={saving}>
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button variant="outline" className={`w-full ${restaurant.ownerIsActive ? 'text-red-600 hover:bg-red-50 border-red-200' : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'}`} onClick={() => setShowOwnerConfirm(true)}>
                    {restaurant.ownerIsActive ? 'Deactivate Owner Account' : 'Activate Owner Account'}
                  </Button>
                )}
              </div>
            </CardContent>
          </Card>

          {/* Configuration & Health Card */}
          <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
            <CardHeader className="pb-2 border-b border-gray-100">
              <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
                <Activity className="w-5 h-5 text-teal-500" />
                Configuration Health
              </CardTitle>
            </CardHeader>
            <CardContent className="pt-4">
              <div className="grid grid-cols-2 gap-4">
                <div className="bg-gray-50 p-4 rounded-xl border border-gray-100 text-center">
                  <div className="text-xs text-gray-500 uppercase font-bold mb-1">Payment Setup</div>
                  {restaurant.hasPaymentConfigured ? (
                    <div className="text-emerald-600 font-bold">Configured</div>
                  ) : (
                    <div className="text-red-500 font-bold">Missing</div>
                  )}
                </div>
                <div className="bg-gray-50 p-4 rounded-xl border border-gray-100 text-center">
                  <div className="text-xs text-gray-500 uppercase font-bold mb-1">Menu Items</div>
                  <div className="text-gray-900 font-bold text-xl">{restaurant.menuItemsCount}</div>
                </div>
                <div className="bg-gray-50 p-4 rounded-xl border border-gray-100 text-center">
                  <div className="text-xs text-gray-500 uppercase font-bold mb-1">Total Orders</div>
                  <div className="text-gray-900 font-bold text-xl">{restaurant.ordersCount}</div>
                </div>
                <div className="bg-gray-50 p-4 rounded-xl border border-gray-100 text-center">
                  <div className="text-xs text-gray-500 uppercase font-bold mb-1">Logo</div>
                  {restaurant.logo ? (
                    <div className="text-emerald-600 font-bold">Present</div>
                  ) : (
                    <div className="text-gray-400 font-bold">Missing</div>
                  )}
                </div>
              </div>
            </CardContent>
          </Card>

          {/* Lifecycle Management Card */}
          <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
            <CardHeader className="pb-2 border-b border-gray-100">
              <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
                <ShieldAlert className="w-5 h-5 text-rose-500" />
                Tenant Lifecycle Management
              </CardTitle>
            </CardHeader>
            <CardContent className="pt-4">
              <div className="mb-4 text-sm text-gray-600">
                <p>Modifying the lifecycle state affects the restaurant's operational availability.</p>
                <ul className="list-disc ml-5 mt-2 space-y-1 text-xs text-gray-500">
                  <li>Disabling a tenant restricts public access and order processing.</li>
                  <li>Data (menus, orders, tokens) is preserved safely.</li>
                </ul>
              </div>

              {showDeactivateConfirm ? (
                <div className="bg-rose-50 border border-rose-200 p-4 rounded-xl mb-4">
                  <p className="text-sm font-bold text-rose-800 mb-3">
                    Are you sure you want to {restaurant.isActive ? 'disable' : 'activate'} this restaurant tenant?
                  </p>
                  <div className="flex gap-2">
                    <Button variant="outline" onClick={() => setShowDeactivateConfirm(false)}>Cancel</Button>
                    <Button className="bg-rose-600 hover:bg-rose-700 text-white" onClick={toggleLifecycle} disabled={saving}>
                      {saving ? 'Processing...' : 'Confirm'}
                    </Button>
                  </div>
                </div>
              ) : (
                <Button 
                  className={`w-full py-4 font-bold text-lg mb-4 ${restaurant.isActive ? 'bg-rose-600 hover:bg-rose-700 text-white' : 'bg-emerald-600 hover:bg-emerald-700 text-white'}`}
                  onClick={() => setShowDeactivateConfirm(true)}
                >
                  {restaurant.isActive ? 'Disable Tenant' : 'Activate Tenant'}
                </Button>
              )}

              {/* Block Access Section */}
              <div className="mt-6 pt-6 border-t border-gray-100">
                <h4 className="text-sm font-bold text-gray-700 uppercase mb-2">Access Control</h4>
                <p className="text-xs text-gray-500 mb-4">
                  Blocking access prevents the restaurant from using the platform entirely. Use this for administrative enforcement.
                </p>
                {showBlockConfirm ? (
                  <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl">
                    <p className="text-sm font-bold text-orange-800 mb-3">
                      Are you sure you want to {restaurant.accessStatus === AccessStatus.Blocked ? 'restore' : 'block'} access for this restaurant?
                    </p>
                    <div className="flex gap-2">
                      <Button variant="outline" onClick={() => setShowBlockConfirm(false)}>Cancel</Button>
                      <Button className="bg-orange-600 hover:bg-orange-700 text-white" onClick={toggleAccessStatus} disabled={saving}>
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button 
                    className={`w-full py-4 font-bold text-lg ${restaurant.accessStatus === AccessStatus.Blocked ? 'bg-emerald-600 hover:bg-emerald-700 text-white' : 'bg-orange-600 hover:bg-orange-700 text-white'}`}
                    onClick={() => setShowBlockConfirm(true)}
                  >
                    {restaurant.accessStatus === AccessStatus.Blocked ? 'Restore Access' : 'Block Access'}
                  </Button>
                )}
              </div>
            </CardContent>
          </Card>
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
                  <Button type="submit" disabled={saving} className="bg-indigo-600 hover:bg-indigo-700">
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
