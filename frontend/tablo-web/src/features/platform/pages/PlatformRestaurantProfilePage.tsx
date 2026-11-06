import React, { useEffect, useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import {
  fetchPlatformRestaurantById,
  updatePlatformRestaurant,
  updateOwnerStatus,
  blockRestaurantAccess,
  restoreRestaurantAccess,
  fetchPlatformPlans,
  fetchRestaurantSubscription,
  assignRestaurantPlan,
} from '../../../services/api';
import type {
  PlatformRestaurantResponse,
  SubscriptionPlan,
  RestaurantSubscriptionDetails,
  ModuleOverrideState,
} from '../../../services/api';
import { AccessStatus } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { Badge } from '../../../components/ui/Badge';
import {
  ArrowLeft,
  Building2,
  User,
  Activity,
  Edit2,
  ShieldAlert,
  XCircle,
  Layers,
  CheckCircle2,
  Save,
  AlertTriangle,
} from 'lucide-react';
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

  // Subscription & Entitlements State
  const [subDetails, setSubDetails] = useState<RestaurantSubscriptionDetails | null>(null);
  const [plans, setPlans] = useState<SubscriptionPlan[]>([]);
  const [subForm, setSubForm] = useState<{
    planId: string;
    startDate: string;
    endDate: string;
    overrides: Record<string, ModuleOverrideState>;
  }>({
    planId: '',
    startDate: '',
    endDate: '',
    overrides: {},
  });
  const [savingSub, setSavingSub] = useState(false);
  const [subError, setSubError] = useState<string | null>(null);
  const [subSuccess, setSubSuccess] = useState<string | null>(null);

  const loadData = React.useCallback(async () => {
    try {
      setLoading(true);
      setError(null);
      const [restRes, subRes, plansRes] = await Promise.all([
        fetchPlatformRestaurantById(id!),
        fetchRestaurantSubscription(id!),
        fetchPlatformPlans(),
      ]);

      if (restRes.succeeded && restRes.data) {
        setRestaurant(restRes.data);
      } else {
        setError(restRes.message || 'Failed to load restaurant details');
      }

      if (plansRes.succeeded && plansRes.data) {
        setPlans(plansRes.data);
      }

      if (subRes.succeeded && subRes.data) {
        const details = subRes.data;
        setSubDetails(details);
        const initialOverrides: Record<string, ModuleOverrideState> = {};
        details.modules.forEach(m => {
          initialOverrides[m.moduleKey] = m.overrideState;
        });

        setSubForm({
          planId: details.planId || '',
          startDate: details.startUtc ? details.startUtc.split('T')[0] : '',
          endDate: details.endUtc ? details.endUtc.split('T')[0] : '',
          overrides: initialOverrides,
        });
      }
    } catch {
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
      isActive: restaurant.isActive,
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
    } catch {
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
        isActive: !restaurant.isActive,
      };
      const res = await updatePlatformRestaurant(restaurant.id, payload);
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
        setShowDeactivateConfirm(false);
      }
    } catch {
      alert('Failed to update restaurant status');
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
        setRestaurant({ ...restaurant, ownerIsActive: !restaurant.ownerIsActive });
        setShowOwnerConfirm(false);
      }
    } catch {
      alert('Failed to update owner status');
    } finally {
      setSaving(false);
    }
  };

  const toggleAccessStatus = async () => {
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      if (restaurant.accessStatus === AccessStatus.Blocked) {
        const res = await restoreRestaurantAccess(restaurant.id);
        if (res.succeeded) {
          setRestaurant({ ...restaurant, accessStatus: AccessStatus.Active });
          setShowBlockConfirm(false);
        }
      } else {
        const res = await blockRestaurantAccess(restaurant.id);
        if (res.succeeded) {
          setRestaurant({ ...restaurant, accessStatus: AccessStatus.Blocked });
          setShowBlockConfirm(false);
        }
      }
    } catch {
      alert('Failed to update access status');
    } finally {
      setSaving(false);
    }
  };

  const handleOverrideChange = (moduleKey: string, state: ModuleOverrideState) => {
    setSubForm(prev => ({
      ...prev,
      overrides: {
        ...prev.overrides,
        [moduleKey]: state,
      },
    }));
  };

  const handleSaveSubscription = async (e: React.FormEvent) => {
    e.preventDefault();
    if (savingSub || !restaurant) return;

    setSavingSub(true);
    setSubError(null);
    setSubSuccess(null);

    try {
      const payload = {
        planId: subForm.planId ? subForm.planId : null,
        subscriptionStartUtc: subForm.startDate ? new Date(subForm.startDate).toISOString() : null,
        subscriptionEndUtc: subForm.endDate ? new Date(subForm.endDate).toISOString() : null,
        moduleOverrides: subForm.overrides,
      };

      const res = await assignRestaurantPlan(restaurant.id, payload);
      if (res.succeeded && res.data) {
        setSubDetails(res.data);
        setSubSuccess('Subscription plan and module overrides saved successfully.');
        setTimeout(() => setSubSuccess(null), 4000);
      } else {
        setSubError(res.message || 'Failed to save subscription');
      }
    } catch {
      setSubError('An unexpected error occurred while saving.');
    } finally {
      setSavingSub(false);
    }
  };

  if (loading) {
    return (
      <AppShell>
        <div className="py-20 text-center text-gray-400">Loading restaurant details...</div>
      </AppShell>
    );
  }

  if (error || !restaurant) {
    return (
      <AppShell>
        <div className="max-w-xl mx-auto py-12 text-center space-y-4">
          <div className="p-4 bg-rose-50 border border-rose-200 text-rose-700 rounded-2xl text-sm">
            {error || 'Restaurant not found.'}
          </div>
          <Button variant="outline" onClick={() => navigate('/platform/restaurants')}>
            Back to Restaurants
          </Button>
        </div>
      </AppShell>
    );
  }

  // Selected plan in form
  const selectedPlan = plans.find(p => p.id === subForm.planId);

  return (
    <AppShell>
      <div className="space-y-6 select-none max-w-5xl mx-auto pb-16">
        {/* Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-4">
          <div className="flex items-center gap-4">
            <button
              onClick={() => navigate('/platform/restaurants')}
              className="p-2 bg-white border border-gray-200 rounded-full hover:bg-gray-50 text-gray-500 transition-colors cursor-pointer shrink-0"
            >
              <ArrowLeft className="w-5 h-5" />
            </button>
            <div>
              <div className="flex items-center gap-3">
                <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">{restaurant.name}</h1>
                <Badge variant={restaurant.isActive ? 'emerald' : 'slate'} size="sm">
                  {restaurant.isActive ? 'ACTIVE' : 'DISABLED'}
                </Badge>
                {restaurant.accessStatus === AccessStatus.Blocked && (
                  <Badge variant="rose" size="sm" className="flex items-center gap-1">
                    <XCircle className="w-3 h-3" /> BLOCKED
                  </Badge>
                )}
              </div>
              <p className="text-gray-500 text-sm mt-1 font-medium">
                ID: <span className="font-mono text-xs text-gray-400">{restaurant.id}</span>
              </p>
            </div>
          </div>
          <Button variant="outline" onClick={openEditModal} className="shrink-0 bg-white">
            <Edit2 className="w-4 h-4 mr-2" />
            Edit Info
          </Button>
        </div>

        {/* ── COMMERCIAL PLAN & MODULE CONTROLS CARD ─────────────────────── */}
        <Card className="border-gray-200 shadow-sm overflow-hidden ring-1 ring-emerald-500/10">
          <CardHeader className="pb-4 border-b border-gray-100 bg-emerald-50/40 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div className="flex items-center gap-3">
              <div className="w-9 h-9 rounded-xl bg-emerald-600 text-white flex items-center justify-center shadow-xs">
                <Layers className="w-5 h-5" />
              </div>
              <div>
                <CardTitle className="text-base font-bold text-gray-900">
                  Plan & Modular Entitlements
                </CardTitle>
                <p className="text-xs text-gray-500 mt-0.5">
                  Assign a commercial tier, set operational subscription dates, and customize module overrides.
                </p>
              </div>
            </div>
            {subDetails && (
              <div className="flex items-center gap-2">
                <span className="text-xs text-gray-500 font-medium">Status:</span>
                <Badge
                  variant={
                    subDetails.status === 'Active'
                      ? 'emerald'
                      : subDetails.status.includes('Expired')
                      ? 'rose'
                      : 'slate'
                  }
                  size="sm"
                >
                  {subDetails.status}
                </Badge>
              </div>
            )}
          </CardHeader>

          <CardContent className="pt-6 space-y-6">
            {subError && (
              <div className="p-3 bg-rose-50 border border-rose-200 text-rose-700 rounded-xl text-xs flex items-center gap-2">
                <AlertTriangle className="w-4 h-4 shrink-0" />
                <span>{subError}</span>
              </div>
            )}

            {subSuccess && (
              <div className="p-3 bg-emerald-50 border border-emerald-200 text-emerald-700 rounded-xl text-xs flex items-center gap-2">
                <CheckCircle2 className="w-4 h-4 shrink-0" />
                <span>{subSuccess}</span>
              </div>
            )}

            <form onSubmit={handleSaveSubscription} className="space-y-6">
              {/* Plan & Dates Selector */}
              <div className="grid grid-cols-1 md:grid-cols-3 gap-4 p-4 bg-gray-50 rounded-2xl border border-gray-100">
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-700 uppercase">Commercial Plan</label>
                  <select
                    value={subForm.planId}
                    onChange={e => setSubForm({ ...subForm, planId: e.target.value })}
                    className="w-full px-3 py-2 bg-white border border-gray-300 rounded-xl text-xs font-semibold text-gray-900 focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                  >
                    <option value="">No Plan (Custom / Legacy)</option>
                    {plans.map(p => (
                      <option key={p.id} value={p.id}>
                        {p.name} {p.annualPrice ? `(${p.currency} ${p.annualPrice}/yr)` : ''}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-700 uppercase">Subscription Start</label>
                  <Input
                    type="date"
                    value={subForm.startDate}
                    onChange={e => setSubForm({ ...subForm, startDate: e.target.value })}
                    className="bg-white text-xs"
                  />
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-700 uppercase">Subscription End</label>
                  <Input
                    type="date"
                    value={subForm.endDate}
                    onChange={e => setSubForm({ ...subForm, endDate: e.target.value })}
                    className="bg-white text-xs"
                  />
                </div>

                <div className="md:col-span-3 text-[11px] text-gray-500 pt-1 border-t border-gray-200/60 leading-relaxed">
                  <strong>Policy Notice:</strong> Operational subscription dates record administrative tracking. Expiry alone does not automatically terminate restaurant service without explicit platform administrator intervention.
                </div>
              </div>

              {/* Module Overrides Table */}
              <div className="space-y-3">
                <div className="flex items-center justify-between">
                  <h3 className="text-xs font-extrabold text-gray-700 uppercase tracking-wider">
                    Module Access & Restaurant Overrides
                  </h3>
                  <span className="text-[11px] text-gray-500">
                    {subForm.planId ? 'Defaults inherit from selected plan' : 'Independent module assignment'}
                  </span>
                </div>

                <div className="border border-gray-200 rounded-2xl overflow-hidden divide-y divide-gray-100">
                  {subDetails?.modules.map(mod => {
                    const currentOverride = subForm.overrides[mod.moduleKey] ?? 0;
                    const isPlanDefaultIncluded = selectedPlan
                      ? selectedPlan.includedModules.includes(mod.moduleKey)
                      : false;

                    // Resolve candidate effective status
                    const isEffective = currentOverride === 1
                      ? true
                      : currentOverride === 2
                      ? false
                      : isPlanDefaultIncluded;

                    return (
                      <div
                        key={mod.moduleKey}
                        className="p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3 hover:bg-gray-50/50 transition"
                      >
                        <div className="space-y-0.5">
                          <div className="flex items-center gap-2">
                            <span className="text-sm font-bold text-gray-900">{mod.moduleName}</span>
                            <Badge
                              variant={isEffective ? 'emerald' : 'slate'}
                              size="sm"
                              className="text-[10px]"
                            >
                              {isEffective ? 'Effective: Active' : 'Effective: Inactive'}
                            </Badge>
                          </div>
                          <p className="text-xs text-gray-500">
                            Plan Default:{' '}
                            <span className="font-semibold text-gray-700">
                              {subForm.planId
                                ? isPlanDefaultIncluded
                                  ? 'Included in plan'
                                  : 'Not included'
                                : 'No plan assigned'}
                            </span>
                          </p>
                        </div>

                        {/* 3-State Override Selector */}
                        <div className="flex items-center gap-1 bg-gray-100 p-1 rounded-xl self-start sm:self-center shrink-0">
                          <button
                            type="button"
                            onClick={() => handleOverrideChange(mod.moduleKey, 0)}
                            className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition cursor-pointer ${
                              currentOverride === 0
                                ? 'bg-white text-gray-900 shadow-xs'
                                : 'text-gray-500 hover:text-gray-900'
                            }`}
                          >
                            Plan Default
                          </button>
                          <button
                            type="button"
                            onClick={() => handleOverrideChange(mod.moduleKey, 1)}
                            className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition cursor-pointer ${
                              currentOverride === 1
                                ? 'bg-emerald-600 text-white shadow-xs'
                                : 'text-gray-500 hover:text-gray-900'
                            }`}
                          >
                            Always Enable
                          </button>
                          <button
                            type="button"
                            onClick={() => handleOverrideChange(mod.moduleKey, 2)}
                            className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition cursor-pointer ${
                              currentOverride === 2
                                ? 'bg-rose-600 text-white shadow-xs'
                                : 'text-gray-500 hover:text-gray-900'
                            }`}
                          >
                            Always Disable
                          </button>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>

              {/* Staff Navigation Preview */}
              <div className="p-4 bg-slate-50 border border-slate-200 rounded-2xl space-y-2 text-xs">
                <span className="font-bold text-slate-800 uppercase tracking-wider block">
                  Staff Navigation Preview:
                </span>
                <p className="text-slate-600 leading-relaxed">
                  Based on these effective entitlements, restaurant staff with appropriate employee roles will see the following dashboard entries:
                </p>
                <div className="flex flex-wrap gap-2 pt-1">
                  <span className="px-2.5 py-1 bg-white border border-slate-200 rounded-lg font-semibold text-slate-700">
                    Dashboard
                  </span>
                  <span className="px-2.5 py-1 bg-white border border-slate-200 rounded-lg font-semibold text-slate-700">
                    Menu Management
                  </span>
                  {(subForm.overrides['DigitalMenu'] === 1 || (subForm.overrides['DigitalMenu'] !== 2 && selectedPlan?.includedModules.includes('DigitalMenu'))) && (
                    <span className="px-2.5 py-1 bg-emerald-50 border border-emerald-200 rounded-lg font-semibold text-emerald-800">
                      Digital Menu
                    </span>
                  )}
                  {(subForm.overrides['OnlineOrdering'] === 1 || (subForm.overrides['OnlineOrdering'] !== 2 && selectedPlan?.includedModules.includes('OnlineOrdering'))) && (
                    <>
                      <span className="px-2.5 py-1 bg-sky-50 border border-sky-200 rounded-lg font-semibold text-sky-800">
                        Orders
                      </span>
                      <span className="px-2.5 py-1 bg-sky-50 border border-sky-200 rounded-lg font-semibold text-sky-800">
                        Stock Availability
                      </span>
                    </>
                  )}
                  {(subForm.overrides['CollectionScanner'] === 1 || (subForm.overrides['CollectionScanner'] !== 2 && selectedPlan?.includedModules.includes('CollectionScanner'))) && (
                    <span className="px-2.5 py-1 bg-purple-50 border border-purple-200 rounded-lg font-semibold text-purple-800">
                      Collection Scanner
                    </span>
                  )}
                  {(subForm.overrides['CounterBilling'] === 1 || (subForm.overrides['CounterBilling'] !== 2 && selectedPlan?.includedModules.includes('CounterBilling'))) && (
                    <span className="px-2.5 py-1 bg-amber-50 border border-amber-200 rounded-lg font-semibold text-amber-800">
                      Counter Billing
                    </span>
                  )}
                  {(subForm.overrides['Reports'] === 1 || (subForm.overrides['Reports'] !== 2 && selectedPlan?.includedModules.includes('Reports'))) && (
                    <span className="px-2.5 py-1 bg-indigo-50 border border-indigo-200 rounded-lg font-semibold text-indigo-800">
                      Reports
                    </span>
                  )}
                </div>
                <p className="text-[11px] text-slate-500 pt-1">
                  * Note: Staff users also require specific permissions (e.g. <code>order.create</code> for Counter Billing) to access privileged screens.
                </p>
              </div>

              {/* Submit Button */}
              <div className="flex justify-end pt-2">
                <Button
                  type="submit"
                  variant="primary"
                  disabled={savingSub}
                  className="bg-emerald-600 hover:bg-emerald-700 text-white font-bold px-6 shadow-sm"
                >
                  <Save className="w-4 h-4 mr-2" />
                  {savingSub ? 'Saving...' : 'Save Plan & Module Overrides'}
                </Button>
              </div>
            </form>
          </CardContent>
        </Card>

        {/* Existing Overview & Life Cycle Cards */}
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
                    <div className="text-sm text-gray-700">
                      {new Date(restaurant.createdAtUtc).toLocaleDateString('en-US', {
                        month: 'short',
                        day: 'numeric',
                        year: 'numeric',
                      })}
                    </div>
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
                          <Button variant="outline" size="sm" onClick={() => setShowOwnerConfirm(false)}>
                            Cancel
                          </Button>
                          <Button
                            size="sm"
                            className="bg-orange-600 hover:bg-orange-700 text-white"
                            onClick={toggleOwnerStatus}
                            disabled={saving}
                          >
                            {saving ? 'Processing...' : 'Confirm'}
                          </Button>
                        </div>
                      </div>
                    ) : (
                      <Button
                        variant="outline"
                        size="sm"
                        className={`w-full ${
                          restaurant.ownerIsActive
                            ? 'text-red-600 hover:bg-red-50 border-red-200'
                            : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'
                        }`}
                        onClick={() => setShowOwnerConfirm(true)}
                      >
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

            {/* Restaurant Status Card */}
            <Card className="border-gray-100 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-50 bg-gray-50/50">
                <CardTitle className="text-sm font-semibold text-gray-800 flex items-center gap-2">
                  <ShieldAlert className="w-4 h-4 text-orange-500" />
                  Restaurant Status
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-4">
                <div className="text-sm text-gray-600 leading-relaxed">
                  Disabling a restaurant temporarily suspends online ordering and customer access while preserving all restaurant settings, menus, and order history.
                </div>
                {showDeactivateConfirm ? (
                  <div className="bg-rose-50 border border-rose-200 p-4 rounded-xl">
                    <p className="text-sm font-bold text-rose-800 mb-3">
                      Are you sure you want to {restaurant.isActive ? 'disable' : 'activate'} this restaurant?
                    </p>
                    <div className="flex gap-2">
                      <Button variant="outline" size="sm" onClick={() => setShowDeactivateConfirm(false)}>
                        Cancel
                      </Button>
                      <Button
                        size="sm"
                        className="bg-rose-600 hover:bg-rose-700 text-white"
                        onClick={toggleLifecycle}
                        disabled={saving}
                      >
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button
                    variant="outline"
                    className={`w-full font-bold ${
                      restaurant.isActive
                        ? 'text-rose-600 hover:bg-rose-50 border-rose-200'
                        : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'
                    }`}
                    onClick={() => setShowDeactivateConfirm(true)}
                  >
                    {restaurant.isActive ? 'Disable Restaurant' : 'Activate Restaurant'}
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
                      <Button variant="outline" size="sm" onClick={() => setShowBlockConfirm(false)}>
                        Cancel
                      </Button>
                      <Button
                        size="sm"
                        className="bg-orange-600 hover:bg-orange-700 text-white"
                        onClick={toggleAccessStatus}
                        disabled={saving}
                      >
                        {saving ? 'Processing...' : 'Confirm'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button
                    variant="primary"
                    className={`w-full font-bold ${
                      restaurant.accessStatus === AccessStatus.Blocked
                        ? 'bg-emerald-600 hover:bg-emerald-700'
                        : 'bg-rose-600 hover:bg-rose-700'
                    }`}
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
          <div className="fixed inset-0 bg-gray-900/50 backdrop-blur-xs flex items-center justify-center z-50 p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-lg overflow-hidden">
              <div className="p-6 border-b border-gray-100 flex justify-between items-center bg-gray-50">
                <h2 className="text-lg font-bold text-gray-900">Edit Restaurant Profile</h2>
                <button onClick={() => setShowEditModal(false)} className="text-gray-400 hover:text-gray-900">
                  ✕
                </button>
              </div>
              <form onSubmit={handleEditSubmit} className="p-6 space-y-4">
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Restaurant Name</label>
                  <Input
                    required
                    value={editForm.name}
                    onChange={e => setEditForm({ ...editForm, name: e.target.value })}
                    className="bg-gray-50"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Address</label>
                  <Input
                    value={editForm.address}
                    onChange={e => setEditForm({ ...editForm, address: e.target.value })}
                    className="bg-gray-50"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Phone</label>
                  <Input
                    value={editForm.phone}
                    onChange={e => setEditForm({ ...editForm, phone: e.target.value })}
                    className="bg-gray-50"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-500 uppercase">Logo URL</label>
                  <Input
                    value={editForm.logo}
                    onChange={e => setEditForm({ ...editForm, logo: e.target.value })}
                    className="bg-gray-50"
                  />
                </div>
                <div className="pt-4 flex justify-end gap-3">
                  <Button type="button" variant="outline" onClick={() => setShowEditModal(false)}>
                    Cancel
                  </Button>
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
