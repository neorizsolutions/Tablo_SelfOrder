import { MenuThemeAccess } from '../components/MenuThemeControls';
import { getRestaurantReadiness } from '../restaurantReadiness';
import React, { useEffect, useState, useCallback } from 'react';
import { AnnualFeeForm } from '../components/AnnualFeeForm';
import { useParams, useNavigate } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import {
  fetchPlatformRestaurantById,
  updatePlatformRestaurant,
  deletePlatformRestaurant,
  blockRestaurantAccess,
  restoreRestaurantAccess,
  fetchAuditLogs,
} from '../../../services/api';
import type {
  PlatformRestaurantResponse,
  AuditLogResponse,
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
  ShieldCheck,
  XCircle,
  Layers,
  CheckCircle2,
  Save,
  AlertTriangle,
  History,
  FileText,
  Clock,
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
  const [editForm, setEditForm] = useState<{
    name: string;
    address: string;
    phone: string;
    logo: string;
    isActive: boolean;
  }>({
    name: '',
    address: '',
    phone: '',
    logo: '',
    isActive: true,
  });
  const [saving, setSaving] = useState(false);

  // Lifecycle & Access State
  const [showBlockConfirm, setShowBlockConfirm] = useState(false);
  const [blockReason, setBlockReason] = useState('');

  // Owner State

  const [pendingAccess, setPendingAccess] = useState<Record<string, boolean>>({});
  const [savingSub, setSavingSub] = useState(false);
  const [subError, setSubError] = useState<string | null>(null);
  const [subSuccess, setSubSuccess] = useState<string | null>(null);

  // Recent Audit Logs State
  const [recentLogs, setRecentLogs] = useState<AuditLogResponse[]>([]);
  const [loadingLogs, setLoadingLogs] = useState(false);

  const loadLogs = useCallback(async (restaurantId: string) => {
    try {
      setLoadingLogs(true);
      const res = await fetchAuditLogs(1, 10, restaurantId);
      if (res.succeeded && res.data) {
        setRecentLogs(res.data.items);
      }
    } catch {
      // Non-critical, ignore
    } finally {
      setLoadingLogs(false);
    }
  }, []);

  const loadData = useCallback(async () => {
    if (!id) return;
    try {
      setLoading(true);
      setError(null);
      const result = await fetchPlatformRestaurantById(id);
      if (result.succeeded && result.data) {
        setRestaurant(result.data);
        setPendingAccess({});
      } else setError(result.message || 'Failed to load restaurant details');

      await loadLogs(id);
    } catch {
      setError('An error occurred while loading');
    } finally {
      setLoading(false);
    }
  }, [id, loadLogs]);

  useEffect(() => {
    loadData();
  }, [loadData]);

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
        await loadLogs(restaurant.id);
      } else {
        alert(res.message || 'Update failed');
      }
    } catch {
      alert('An error occurred');
    } finally {
      setSaving(false);
    }
  };

  const [deleteName, setDeleteName] = useState('');
  const [deleteError, setDeleteError] = useState<string | null>(null);
  const deleteRestaurant = async () => {
    if (!restaurant || saving || deleteName !== restaurant.name) return;
    setSaving(true);
    setDeleteError(null);
    try {
      const result = await deletePlatformRestaurant(restaurant.id);
      if (result.succeeded) navigate('/platform/restaurants');
      else setDeleteError(result.message || 'Could not delete restaurant.');
    } catch {
      setDeleteError('Could not delete restaurant.');
    } finally {
      setSaving(false);
    }
  };

  const toggleAccessStatus = async () => {
    if (saving || !restaurant) return;
    setSaving(true);
    try {
      if ((!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked)) {
        const res = await restoreRestaurantAccess(restaurant.id, blockReason || undefined);
        if (res.succeeded) {
          setRestaurant({ ...restaurant, isActive: true, accessStatus: AccessStatus.Active });
          setShowBlockConfirm(false);
          setBlockReason('');
          await loadLogs(restaurant.id);
        }
      } else {
        const res = await blockRestaurantAccess(restaurant.id, blockReason || undefined);
        if (res.succeeded) {
          setRestaurant({ ...restaurant, accessStatus: AccessStatus.Blocked });
          setShowBlockConfirm(false);
          setBlockReason('');
          await loadLogs(restaurant.id);
        }
      }
    } catch {
      alert('Failed to update access status');
    } finally {
      setSaving(false);
    }
  };

  const features = [
    { key: 'OnlineOrdering', label: 'Orders / Self-service Ordering', description: 'Staff orders and guest phone ordering.' },
    { key: 'DigitalMenu', label: 'Digital Menu', description: 'Browse-only QR menu and its management screen.' },
    { key: 'CollectionScanner', label: 'Collection Scanner', description: 'Requires Self-service Ordering.' },
    { key: 'CounterBilling', label: 'Counter Billing', description: 'Walk-in cash sales.' },
    { key: 'Reports', label: 'Reports', description: 'Sales and revenue reports.' },
  ];
  const orderingEnabled = pendingAccess.OnlineOrdering ?? restaurant?.enabledModules?.includes('OnlineOrdering') ?? false;

  const changeFeature = (key: string, enabled: boolean) => {
    setPendingAccess(previous => {
      const next = { ...previous, [key]: enabled };
      if (key === 'OnlineOrdering' && !enabled) next.CollectionScanner = false;
      return next;
    });
  };

  const saveFeatureAccess = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!restaurant || savingSub || !Object.keys(pendingAccess).length) return;

    setSavingSub(true);
    setSubError(null);
    setSubSuccess(null);

    try {
      const enabledModules = new Set(restaurant.enabledModules);
      for (const [module, enabled] of Object.entries(pendingAccess)) {
        if (enabled) enabledModules.add(module);
        else enabledModules.delete(module);
      }
      if (!enabledModules.has('OnlineOrdering')) enabledModules.delete('CollectionScanner');
      const res = await updatePlatformRestaurant(restaurant.id, { name: restaurant.name, address: restaurant.address, phone: restaurant.phone, logo: restaurant.logo, isActive: restaurant.isActive, enabledModules: [...enabledModules] });
      if (res.succeeded && res.data) {
        setRestaurant(res.data);
        setPendingAccess({});
        setSubSuccess('Feature access saved.');
        await loadLogs(restaurant.id);
        setTimeout(() => setSubSuccess(null), 4000);
      } else {
        setSubError(res.message || 'Failed to save feature configuration.');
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
        <div className="py-24 text-center text-gray-500 font-medium">Loading restaurant profile...</div>
      </AppShell>
    );
  }

  if (error || !restaurant) {
    return (
      <AppShell>
        <div className="max-w-xl mx-auto py-16 text-center space-y-4">
          <div className="p-4 bg-rose-50 border border-rose-200 text-rose-700 rounded-2xl text-sm font-semibold">
            {error || 'Restaurant not found.'}
          </div>
          <Button variant="outline" onClick={() => navigate('/platform/restaurants')}>
            Back to Restaurants Directory
          </Button>
        </div>
      </AppShell>
    );
  }


  return (
    <AppShell>
      <div className="space-y-8 select-none max-w-6xl mx-auto pb-20">
        {/* Navigation & Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
          <div className="flex items-center gap-4">
            <button
              onClick={() => navigate('/platform/restaurants')}
              className="p-2.5 bg-white border border-gray-200 rounded-full hover:bg-gray-50 text-gray-600 transition-colors cursor-pointer shrink-0 shadow-2xs"
              title="Back to Restaurants"
            >
              <ArrowLeft className="w-5 h-5" />
            </button>
            <div>
              <div className="flex flex-wrap items-center gap-3">
                <h1 className="text-3xl font-extrabold text-gray-900 tracking-tight">{restaurant.name}</h1>
                <Badge variant={restaurant.isActive ? 'emerald' : 'slate'} size="sm">
                  {restaurant.isActive ? 'ACTIVE' : 'DISABLED'}
                </Badge>
                {(!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked) && (
                  <Badge variant="rose" size="sm" className="flex items-center gap-1 font-bold">
                    <XCircle className="w-3.5 h-3.5" /> BLOCKED
                  </Badge>
                )}
                
                
              </div>
              <p className="text-gray-500 text-xs mt-1.5 font-medium">
                Restaurant ID: <span className="font-mono text-gray-600">{restaurant.id}</span> • Registered{' '}
                {new Date(restaurant.createdAtUtc).toLocaleDateString('en-US', {
                  month: 'short',
                  day: 'numeric',
                  year: 'numeric',
                })}
              </p>
            </div>
          </div>
          <Button variant="outline" onClick={openEditModal} className="shrink-0 bg-white shadow-2xs">
            <Edit2 className="w-4 h-4 mr-2" />
            Edit Profile
          </Button>
        </div>

        <Card>
          <CardHeader><CardTitle>Restaurant setup</CardTitle></CardHeader>
          <CardContent>
            <ul className="divide-y divide-gray-100">
              {getRestaurantReadiness(restaurant).map(check => (
                <li key={check.label} className="flex items-center justify-between gap-3 py-2 text-sm">
                  <span>{check.label}</span>
                  <Badge variant={check.ready ? 'emerald' : 'amber'}>{check.ready ? 'Complete' : 'Needs attention'}</Badge>
                </li>
              ))}
            </ul>
          </CardContent>
        </Card>
        {/* ── FEATURE ACCESS & MODULAR ENTITLEMENTS CARD ─────────────────────── */}
        <Card className="border-gray-200 shadow-sm overflow-hidden ring-1 ring-emerald-500/20">
          <CardHeader className="pb-5 border-b border-gray-100 bg-linear-to-r from-emerald-50/70 via-teal-50/30 to-white flex flex-col md:flex-row md:items-center justify-between gap-4">
            <div className="flex items-center gap-3.5">
              <div className="w-10 h-10 rounded-xl bg-emerald-600 text-white flex items-center justify-center shadow-xs">
                <Layers className="w-5 h-5" />
              </div>
              <div>
                <CardTitle className="text-lg font-bold text-gray-900">
                  Feature Access & Modular Entitlements
                </CardTitle>
                <p className="text-xs text-gray-600 mt-0.5">
                  Super Admin decides which features the restaurant can use. Individual staff permissions govern employee actions.
                </p>
              </div>
            </div>
          </CardHeader>

          <CardContent className="pt-6 space-y-6">
            {subError && (
              <div className="p-4 bg-rose-50 border border-rose-200 text-rose-800 rounded-xl text-xs flex items-start gap-2.5 font-medium">
                <AlertTriangle className="w-4 h-4 text-rose-600 shrink-0 mt-0.5" />
                <span>{subError}</span>
              </div>
            )}

            {subSuccess && (
              <div className="p-4 bg-emerald-50 border border-emerald-200 text-emerald-800 rounded-xl text-xs flex items-center gap-2.5 font-semibold">
                <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0" />
                <span>{subSuccess}</span>
              </div>
            )}

            <form onSubmit={saveFeatureAccess} className="space-y-4">
              {features.map(({ key, label, description }) => {
                const dependencyDisabled = key === 'CollectionScanner' && !orderingEnabled;
                const enabled = !dependencyDisabled && (pendingAccess[key] ?? restaurant.enabledModules?.includes(key) ?? false);
                return (
                  <label key={key} className="flex items-center justify-between gap-4 rounded-xl border p-4">
                    <span>
                      <span className="block font-semibold">{label}</span>
                      <span className="block text-sm text-gray-600">{description}</span>
                    </span>
                    <input aria-label={label} type="checkbox" role="switch" checked={enabled}
                      disabled={savingSub || dependencyDisabled}
                      onChange={event => changeFeature(key, event.target.checked)} />
                  </label>
                );
              })}
              <p className="text-sm text-gray-600">Turning off Self-service Ordering also turns off Collection Scanner.</p>
              <Button type="submit" disabled={savingSub || !Object.keys(pendingAccess).length}>
                <Save className="mr-2 h-4 w-4" /> Save feature access
              </Button>
            </form>
          </CardContent>
        </Card>

        {/* Existing Overview & Life Cycle Cards */}
        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <div className="space-y-6">
            {/* Restaurant Overview Card */}
            <Card className="border-gray-200 shadow-sm">
              <CardHeader className="flex flex-row justify-between items-center pb-4 border-b border-gray-100 bg-gray-50/50">
                <CardTitle className="text-sm font-bold text-gray-800 flex items-center gap-2">
                  <Building2 className="w-4 h-4 text-emerald-600" />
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
                    <div className="text-sm text-gray-700 font-medium">
                      {new Date(restaurant.createdAtUtc).toLocaleDateString('en-US', {
                        month: 'short',
                        day: 'numeric',
                        year: 'numeric',
                      })}
                    </div>
                  </div>
                  <div className="md:col-span-2 pt-2 border-t border-gray-100"></div>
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
            <Card className="border-gray-200 shadow-sm">
              <CardHeader className="flex flex-row justify-between items-center pb-4 border-b border-gray-100 bg-gray-50/50">
                <CardTitle className="text-sm font-bold text-gray-800 flex items-center gap-2">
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
                    <div className="text-sm text-gray-700 font-medium">{restaurant.ownerEmail}</div>
                  </div>
                </div>

              </CardContent>
            </Card>
          </div>

          <div className="space-y-6">
            {/* Configuration Health Card */}
            <Card className="border-gray-200 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-100 bg-gray-50/50">
                <CardTitle className="text-sm font-bold text-gray-800 flex items-center gap-2">
                  <Activity className="w-4 h-4 text-indigo-500" />
                  Configuration Health
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5">
                <div className="grid grid-cols-2 gap-4">
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-2xs flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Payment Gateway</div>
                    {restaurant.hasPaymentConfigured ? (
                      <div className="text-sm font-bold text-emerald-600 flex items-center gap-1">✓ Configured</div>
                    ) : (
                      <div className="text-sm font-bold text-rose-500">Not Configured</div>
                    )}
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-2xs flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Logo</div>
                    {restaurant.logo ? (
                      <div className="text-sm font-bold text-emerald-600 flex items-center gap-1">✓ Present</div>
                    ) : (
                      <div className="text-sm font-bold text-gray-400">Missing</div>
                    )}
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-2xs flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Menu Items</div>
                    <div className="text-2xl text-gray-900 font-extrabold">{restaurant.menuItemsCount}</div>
                  </div>
                  <div className="bg-white p-4 rounded-xl border border-gray-100 shadow-2xs flex flex-col justify-center">
                    <div className="text-[11px] text-gray-400 uppercase font-bold tracking-wider mb-1">Total Orders</div>
                    <div className="text-2xl text-gray-900 font-extrabold">{restaurant.ordersCount}</div>
                  </div>
                </div>
              </CardContent>
            </Card>

            <Card>
              <CardHeader><CardTitle>Delete restaurant</CardTitle></CardHeader>
              <CardContent className="space-y-3">
                <p className="text-sm text-gray-600">Removes this restaurant from the directory and closes staff and guest access. Sales and receipts are retained in storage.</p>
                <label className="block text-sm">
                  Type {restaurant.name} to confirm
                  <Input value={deleteName} onChange={event => setDeleteName(event.target.value)} />
                </label>
                {deleteError && <p role="alert" className="text-sm text-red-700">{deleteError}</p>}
                <Button variant="outline" className="text-red-700" disabled={saving || deleteName !== restaurant.name} onClick={deleteRestaurant}>Delete restaurant</Button>
              </CardContent>
            </Card>

            <MenuThemeAccess key={restaurant.id + "-theme"} restaurantId={restaurant.id} initialEnabled={restaurant.customMenuThemeEnabled} />
            <AnnualFeeForm key={restaurant.id} restaurantId={restaurant.id} amount={restaurant.annualSubscriptionAmount} />
            {/* Platform Access Block / Restore Card */}
            <Card className="border-gray-200 shadow-sm">
              <CardHeader className="pb-4 border-b border-gray-100 bg-gray-50/50">
                <CardTitle className="text-sm font-bold text-gray-800 flex items-center gap-2">
                  {(!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked) ? (
                    <ShieldAlert className="w-4 h-4 text-rose-600" />
                  ) : (
                    <ShieldCheck className="w-4 h-4 text-emerald-600" />
                  )}
                  Platform Access Control
                </CardTitle>
              </CardHeader>
              <CardContent className="pt-5 space-y-4">
                <div className="text-sm text-gray-600 leading-relaxed">
                  Blocking platform access immediately revokes all staff and public operations across every module.
                </div>
                {showBlockConfirm ? (
                  <div className="bg-orange-50 border border-orange-200 p-4 rounded-xl space-y-3">
                    <p className="text-sm font-bold text-orange-900">
                      Are you sure you want to {(!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked) ? 'restore' : 'block'} access for {restaurant.name}?
                    </p>
                    <div className="space-y-1">
                      <label className="text-[11px] font-bold text-orange-800 uppercase tracking-wider">
                        Administrative Reason (recorded in audit log):
                      </label>
                      <Input
                        placeholder="e.g. Terms violation review or payment dispute..."
                        value={blockReason}
                        onChange={e => setBlockReason(e.target.value)}
                        className="bg-white text-xs border-orange-200"
                      />
                    </div>
                    <div className="flex gap-2 pt-1">
                      <Button variant="outline" size="sm" onClick={() => setShowBlockConfirm(false)}>
                        Cancel
                      </Button>
                      <Button
                        size="sm"
                        className={`font-bold text-white ${
                          (!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked)
                            ? 'bg-emerald-600 hover:bg-emerald-700'
                            : 'bg-rose-600 hover:bg-rose-700'
                        }`}
                        onClick={toggleAccessStatus}
                        disabled={saving}
                      >
                        {saving ? 'Processing...' : (!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked) ? 'Confirm Restore' : 'Confirm Block'}
                      </Button>
                    </div>
                  </div>
                ) : (
                  <Button
                    variant="primary"
                    className={`w-full font-bold ${
                      (!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked)
                        ? 'bg-emerald-600 hover:bg-emerald-700'
                        : 'bg-rose-600 hover:bg-rose-700'
                    }`}
                    onClick={() => {
                      setBlockReason('');
                      setShowBlockConfirm(true);
                    }}
                  >
                    {(!restaurant.isActive || restaurant.accessStatus === AccessStatus.Blocked) ? 'Restore Platform Access' : 'Block Platform Access'}
                  </Button>
                )}
              </CardContent>
            </Card>
          </div>
        </div>

        {/* ── RECENT ADMINISTRATIVE CHANGES (AUDIT HISTORY) ─────────────────────── */}
        <Card className="border-gray-200 shadow-sm">
          <CardHeader className="pb-4 border-b border-gray-100 bg-gray-50/50 flex flex-row items-center justify-between">
            <CardTitle className="text-sm font-bold text-gray-800 flex items-center gap-2">
              <History className="w-4 h-4 text-indigo-600" />
              Recent Administrative Changes
            </CardTitle>
            <button
              onClick={() => restaurant && loadLogs(restaurant.id)}
              className="text-xs font-bold text-indigo-600 hover:text-indigo-800 transition cursor-pointer"
            >
              Refresh Logs
            </button>
          </CardHeader>
          <CardContent className="p-0">
            {loadingLogs ? (
              <div className="py-8 text-center text-xs font-semibold text-gray-400">Loading audit history...</div>
            ) : recentLogs.length === 0 ? (
              <div className="py-10 text-center text-gray-500">
                <FileText className="w-8 h-8 mx-auto text-gray-300 mb-2" />
                <p className="text-xs font-medium">No administrative audit records logged yet for this restaurant.</p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-xs text-left">
                  <thead className="bg-gray-50/80 text-gray-500 uppercase text-[10px] font-extrabold tracking-wider border-b border-gray-100">
                    <tr>
                      <th className="px-5 py-3">Timestamp (UTC)</th>
                      <th className="px-5 py-3">Action</th>
                      <th className="px-5 py-3">Actor</th>
                      <th className="px-5 py-3">Details / Value Changes</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-100">
                    {recentLogs.map(log => (
                      <tr key={log.id} className="hover:bg-gray-50/60 transition">
                        <td className="px-5 py-3 font-mono text-gray-600 whitespace-nowrap">
                          <span className="flex items-center gap-1.5">
                            <Clock className="w-3 h-3 text-gray-400 shrink-0" />
                            {new Date(log.timestampUtc).toLocaleString('en-US', {
                              month: 'short',
                              day: 'numeric',
                              hour: '2-digit',
                              minute: '2-digit',
                              second: '2-digit',
                              timeZone: 'UTC',
                            })}
                          </span>
                        </td>
                        <td className="px-5 py-3 whitespace-nowrap">
                          <span className="font-semibold text-indigo-900 bg-indigo-50 border border-indigo-100 px-2 py-0.5 rounded-md text-[11px]">
                            {log.actionName}
                          </span>
                        </td>
                        <td className="px-5 py-3 whitespace-nowrap text-gray-700 font-medium">
                          {log.actorRole}
                        </td>
                        <td className="px-5 py-3 text-gray-700 font-medium max-w-md break-words">
                          {log.details || log.reason || '—'}
                          {log.reason && log.details && (
                            <div className="text-[10px] text-gray-500 italic mt-0.5">Reason: {log.reason}</div>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>

        {/* Edit Modal */}
        {showEditModal && (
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
