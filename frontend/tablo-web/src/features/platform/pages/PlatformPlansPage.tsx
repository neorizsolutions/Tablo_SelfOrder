import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import {
  fetchPlatformPlans,
  createPlatformPlan,
  updatePlatformPlan,
  togglePlatformPlanStatus,
  fetchPlanImpactSummary,
  applyPlanToRestaurants,
} from '../../../services/api';
import type {
  SubscriptionPlan,
  CreateSubscriptionPlanRequest,
  PlanImpactSummary,
} from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle, CardDescription } from '../../../components/ui/Card';
import { Button } from '../../../components/ui/Button';
import { Badge } from '../../../components/ui/Badge';
import { Input } from '../../../components/ui/Input';
import {
  Layers,
  PlusCircle,
  Edit2,
  CheckCircle2,
  AlertTriangle,
  Users,
  Eye,
  EyeOff,
  Star,
  RefreshCw,
  X,
} from 'lucide-react';

const ALL_MODULES = [
  { key: 'DigitalMenu', name: 'QR Digital Menu', desc: 'Contactless smartphone menu browsing for tables' },
  { key: 'OnlineOrdering', name: 'Online Ordering', desc: 'Diner self-service ordering with Razorpay online payments' },
  { key: 'CollectionScanner', name: 'Collection Scanner', desc: 'Staff barcode & QR token verification for order pickup (Requires Online Ordering)' },
  { key: 'CounterBilling', name: 'Counter Billing', desc: 'Fast front-desk cashier sales with cash collection and 80mm receipts' },
  { key: 'Reports', name: 'Reports', desc: 'Financial dashboards, sales analytics, and Excel exports' },
];

export const PlatformPlansPage: React.FC = () => {
  const [plans, setPlans] = useState<SubscriptionPlan[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Add / Edit Modal
  const [showModal, setShowModal] = useState(false);
  const [editingPlan, setEditingPlan] = useState<SubscriptionPlan | null>(null);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState<string | null>(null);

  const [form, setForm] = useState<CreateSubscriptionPlanRequest>({
    name: '',
    description: '',
    annualPrice: null,
    currency: 'INR',
    isActive: true,
    isPublic: true,
    isRecommended: false,
    displayOrder: 1,
    includedModules: ['DigitalMenu'],
  });

  // Impact Summary Modal
  const [impactModalOpen, setImpactModalOpen] = useState(false);
  const [impactPlanId, setImpactPlanId] = useState<string | null>(null);
  const [impactSummary, setImpactSummary] = useState<PlanImpactSummary | null>(null);
  const [applyingImpact, setApplyingImpact] = useState(false);

  const loadPlans = async () => {
    try {
      setLoading(true);
      setError(null);
      const res = await fetchPlatformPlans();
      if (res.succeeded && res.data) {
        setPlans(res.data);
      } else {
        setError(res.message || 'Failed to load subscription plans');
      }
    } catch {
      setError('An error occurred while loading subscription plans');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadPlans();
  }, []);

  const openAddModal = () => {
    setEditingPlan(null);
    setForm({
      name: '',
      description: '',
      annualPrice: null,
      currency: 'INR',
      isActive: true,
      isPublic: true,
      isRecommended: false,
      displayOrder: plans.length + 1,
      includedModules: ['DigitalMenu'],
    });
    setFormError(null);
    setShowModal(true);
  };

  const openEditModal = (plan: SubscriptionPlan) => {
    setEditingPlan(plan);
    setForm({
      name: plan.name,
      description: plan.description || '',
      annualPrice: plan.annualPrice ?? null,
      currency: plan.currency || 'INR',
      isActive: plan.isActive,
      isPublic: plan.isPublic,
      isRecommended: plan.isRecommended,
      displayOrder: plan.displayOrder,
      includedModules: [...plan.includedModules],
    });
    setFormError(null);
    setShowModal(true);
  };

  const handleModuleToggle = (modKey: string) => {
    let nextModules = [...form.includedModules];
    if (nextModules.includes(modKey)) {
      nextModules = nextModules.filter(m => m !== modKey);
      // If OnlineOrdering is removed, CollectionScanner must also be removed
      if (modKey === 'OnlineOrdering') {
        nextModules = nextModules.filter(m => m !== 'CollectionScanner');
      }
    } else {
      nextModules.push(modKey);
      // If CollectionScanner is added, OnlineOrdering must also be added
      if (modKey === 'CollectionScanner' && !nextModules.includes('OnlineOrdering')) {
        nextModules.push('OnlineOrdering');
      }
    }
    setForm({ ...form, includedModules: nextModules });
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving) return;

    // Dependency check
    if (form.includedModules.includes('CollectionScanner') && !form.includedModules.includes('OnlineOrdering')) {
      setFormError('Collection Scanner requires Online Ordering to be enabled.');
      return;
    }

    setSaving(true);
    setFormError(null);

    try {
      if (editingPlan) {
        const res = await updatePlatformPlan(editingPlan.id, form);
        if (res.succeeded) {
          setShowModal(false);
          await loadPlans();
        } else {
          setFormError(res.message || 'Failed to update plan');
        }
      } else {
        const res = await createPlatformPlan(form);
        if (res.succeeded) {
          setShowModal(false);
          await loadPlans();
        } else {
          setFormError(res.message || 'Failed to create plan');
        }
      }
    } catch {
      setFormError('An unexpected error occurred while saving.');
    } finally {
      setSaving(false);
    }
  };

  const handleToggleStatus = async (plan: SubscriptionPlan) => {
    try {
      const res = await togglePlatformPlanStatus(plan.id, !plan.isActive);
      if (res.succeeded) {
        await loadPlans();
      } else {
        alert(res.message || 'Failed to update status');
      }
    } catch {
      alert('An error occurred');
    }
  };

  const openImpactModal = async (plan: SubscriptionPlan) => {
    setImpactPlanId(plan.id);
    setImpactSummary(null);
    setImpactModalOpen(true);
    try {
      const res = await fetchPlanImpactSummary(plan.id, plan.includedModules);
      if (res.succeeded && res.data) {
        setImpactSummary(res.data);
      }
    } catch {
      alert('Failed to load plan impact preview.');
    }
  };

  const handleApplyToRestaurants = async () => {
    if (!impactPlanId || applyingImpact) return;
    setApplyingImpact(true);
    try {
      const res = await applyPlanToRestaurants(impactPlanId);
      if (res.succeeded) {
        alert(res.message || `Successfully applied plan changes to assigned restaurants.`);
        setImpactModalOpen(false);
        await loadPlans();
      } else {
        alert(res.message || 'Failed to apply plan changes');
      }
    } catch {
      alert('An error occurred while applying plan changes');
    } finally {
      setApplyingImpact(false);
    }
  };

  return (
    <AppShell>
      <div className="space-y-6 select-none max-w-6xl mx-auto pb-12">
        {/* Header */}
        <div className="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4">
          <div>
            <div className="flex items-center gap-3">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold border border-emerald-100">
                <Layers className="w-5 h-5" />
              </div>
              <div>
                <h1 className="text-2xl sm:text-3xl font-extrabold text-gray-900 tracking-tight">
                  Subscription Plans
                </h1>
                <p className="text-sm text-gray-500">
                  Manage commercial plan tiers, default module bundles, and public marketing catalog.
                </p>
              </div>
            </div>
          </div>
          <Button variant="primary" onClick={openAddModal} className="bg-emerald-600 hover:bg-emerald-700 text-white shrink-0">
            <PlusCircle className="w-4 h-4 mr-2" />
            Create Plan
          </Button>
        </div>

        {error && (
          <div className="p-4 bg-rose-50 border border-rose-200 text-rose-700 rounded-xl text-sm flex items-center gap-2">
            <AlertTriangle className="w-4 h-4 shrink-0" />
            <span>{error}</span>
          </div>
        )}

        {/* Plans Grid */}
        {loading ? (
          <div className="py-20 text-center text-gray-400">Loading subscription plans...</div>
        ) : plans.length === 0 ? (
          <div className="py-20 text-center bg-white rounded-2xl border border-gray-200 p-8 space-y-3">
            <Layers className="w-12 h-12 text-gray-300 mx-auto" />
            <h3 className="text-lg font-bold text-gray-900">No subscription plans configured</h3>
            <p className="text-sm text-gray-500">Create your first commercial tier to begin provisioning restaurants.</p>
            <Button variant="primary" onClick={openAddModal} className="mt-2">
              Create Plan
            </Button>
          </div>
        ) : (
          <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
            {plans.map(plan => (
              <Card
                key={plan.id}
                className={`flex flex-col justify-between transition-all border ${
                  plan.isRecommended
                    ? 'border-emerald-500 shadow-md ring-1 ring-emerald-500/20'
                    : 'border-gray-200 shadow-xs hover:border-gray-300'
                } ${!plan.isActive ? 'opacity-60 bg-gray-50/50' : 'bg-white'}`}
              >
                <div>
                  <CardHeader className="pb-3 border-b border-gray-100 flex flex-row items-start justify-between">
                    <div>
                      <div className="flex items-center gap-2">
                        <CardTitle className="text-lg font-bold text-gray-900">{plan.name}</CardTitle>
                        {plan.isRecommended && (
                          <Badge variant="emerald" size="sm" className="flex items-center gap-1">
                            <Star className="w-3 h-3 fill-emerald-600" /> Recommended
                          </Badge>
                        )}
                      </div>
                      <CardDescription className="text-xs text-gray-500 mt-1 line-clamp-2">
                        {plan.description || 'No description provided.'}
                      </CardDescription>
                    </div>
                  </CardHeader>

                  <CardContent className="pt-4 space-y-4">
                    {/* Price & Status Tags */}
                    <div className="flex items-center justify-between">
                      <div>
                        {plan.annualPrice != null && plan.annualPrice > 0 ? (
                          <div className="text-xl font-extrabold text-gray-900">
                            {plan.currency} {plan.annualPrice.toLocaleString('en-IN')}{' '}
                            <span className="text-xs font-normal text-gray-500">/ yr</span>
                          </div>
                        ) : (
                          <div className="text-sm font-bold text-gray-700 bg-gray-100 px-2.5 py-1 rounded-md inline-block">
                            Contact us for pricing
                          </div>
                        )}
                      </div>
                      <div className="flex items-center gap-1.5">
                        <Badge variant={plan.isActive ? 'emerald' : 'slate'} size="sm">
                          {plan.isActive ? 'Active' : 'Archived'}
                        </Badge>
                        {plan.isPublic ? (
                          <span title="Visible on public overview">
                            <Badge variant="sky" size="sm" className="flex items-center gap-1">
                              <Eye className="w-3 h-3" /> Public
                            </Badge>
                          </span>
                        ) : (
                          <span title="Hidden from public overview">
                            <Badge variant="slate" size="sm" className="flex items-center gap-1">
                              <EyeOff className="w-3 h-3" /> Internal
                            </Badge>
                          </span>
                        )}
                      </div>
                    </div>

                    {/* Included Modules Checklist */}
                    <div className="space-y-2 pt-2 border-t border-gray-100">
                      <div className="text-[11px] font-bold text-gray-400 uppercase tracking-wider">
                        Included Capabilities ({plan.includedModules.length})
                      </div>
                      <div className="space-y-1.5 text-xs">
                        {ALL_MODULES.map(mod => {
                          const isIncluded = plan.includedModules.includes(mod.key);
                          return (
                            <div
                              key={mod.key}
                              className={`flex items-center gap-2 ${
                                isIncluded ? 'text-gray-800 font-semibold' : 'text-gray-400 line-through opacity-60'
                              }`}
                            >
                              <CheckCircle2
                                className={`w-3.5 h-3.5 shrink-0 ${
                                  isIncluded ? 'text-emerald-600' : 'text-gray-300'
                                }`}
                              />
                              <span>{mod.name}</span>
                            </div>
                          );
                        })}
                      </div>
                    </div>

                    {/* Assigned Restaurants stats */}
                    <div className="p-3 bg-gray-50 rounded-xl border border-gray-100 flex items-center justify-between text-xs">
                      <div className="flex items-center gap-2 text-gray-600 font-medium">
                        <Users className="w-4 h-4 text-gray-400" />
                        <span>Assigned Restaurants:</span>
                      </div>
                      <span className="font-extrabold text-gray-900 bg-white px-2.5 py-0.5 rounded border border-gray-200">
                        {plan.assignedRestaurantsCount}
                      </span>
                    </div>
                  </CardContent>
                </div>

                {/* Footer Actions */}
                <div className="p-4 border-t border-gray-100 bg-gray-50/50 rounded-b-2xl flex items-center justify-between gap-2">
                  <div className="flex items-center gap-2">
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => openEditModal(plan)}
                      className="bg-white text-xs h-8"
                    >
                      <Edit2 className="w-3.5 h-3.5 mr-1" />
                      Edit
                    </Button>
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => handleToggleStatus(plan)}
                      className={`text-xs h-8 ${
                        plan.isActive ? 'text-rose-600 hover:bg-rose-50 border-rose-200' : 'text-emerald-600 hover:bg-emerald-50 border-emerald-200'
                      }`}
                    >
                      {plan.isActive ? 'Archive' : 'Activate'}
                    </Button>
                  </div>

                  {plan.assignedRestaurantsCount > 0 && (
                    <Button
                      variant="outline"
                      size="sm"
                      onClick={() => openImpactModal(plan)}
                      className="bg-white text-xs text-indigo-700 hover:bg-indigo-50 border-indigo-200 h-8"
                      title="Review or sync plan changes to assigned restaurants"
                    >
                      <RefreshCw className="w-3.5 h-3.5 mr-1" />
                      Sync
                    </Button>
                  )}
                </div>
              </Card>
            ))}
          </div>
        )}

        {/* Create / Edit Plan Modal */}
        {showModal && (
          <div className="fixed inset-0 bg-gray-900/50 backdrop-blur-xs flex items-center justify-center z-50 p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-xl overflow-hidden animate-in fade-in zoom-in-95">
              <div className="p-6 border-b border-gray-100 flex justify-between items-center bg-gray-50/70">
                <div>
                  <h2 className="text-lg font-bold text-gray-900">
                    {editingPlan ? 'Edit Subscription Plan' : 'Create Subscription Plan'}
                  </h2>
                  <p className="text-xs text-gray-500 mt-0.5">
                    Configure commercial tier parameters and module entitlements.
                  </p>
                </div>
                <button
                  onClick={() => setShowModal(false)}
                  className="p-1 rounded-lg text-gray-400 hover:text-gray-900 hover:bg-gray-100"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>

              <form onSubmit={handleSubmit} className="p-6 space-y-4 max-h-[80vh] overflow-y-auto">
                {formError && (
                  <div className="p-3 bg-rose-50 border border-rose-200 text-rose-700 rounded-xl text-xs flex items-center gap-2">
                    <AlertTriangle className="w-4 h-4 shrink-0" />
                    <span>{formError}</span>
                  </div>
                )}

                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-700 uppercase">Plan Name *</label>
                  <Input
                    required
                    placeholder="e.g. QR Digital Menu, Complete Hospitality Suite"
                    value={form.name}
                    onChange={e => setForm({ ...form, name: e.target.value })}
                  />
                </div>

                <div className="space-y-1">
                  <label className="text-xs font-bold text-gray-700 uppercase">Description</label>
                  <textarea
                    rows={2}
                    className="w-full px-3 py-2 border border-gray-300 rounded-xl text-sm focus:ring-2 focus:ring-emerald-500 focus:outline-none"
                    placeholder="Brief description of whom this plan suits..."
                    value={form.description}
                    onChange={e => setForm({ ...form, description: e.target.value })}
                  />
                </div>

                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-1">
                    <label className="text-xs font-bold text-gray-700 uppercase">Annual Price (Optional)</label>
                    <Input
                      type="number"
                      step="0.01"
                      placeholder="Leave empty for 'Contact us'"
                      value={form.annualPrice ?? ''}
                      onChange={e =>
                        setForm({
                          ...form,
                          annualPrice: e.target.value === '' ? null : parseFloat(e.target.value),
                        })
                      }
                    />
                  </div>
                  <div className="space-y-1">
                    <label className="text-xs font-bold text-gray-700 uppercase">Display Order</label>
                    <Input
                      type="number"
                      value={form.displayOrder}
                      onChange={e => setForm({ ...form, displayOrder: parseInt(e.target.value) || 1 })}
                    />
                  </div>
                </div>

                {/* Included Modules Selector with dependency guidance */}
                <div className="space-y-2 pt-2 border-t border-gray-100">
                  <div className="flex items-center justify-between">
                    <label className="text-xs font-bold text-gray-700 uppercase">
                      Included Modules ({form.includedModules.length})
                    </label>
                    <span className="text-[11px] text-gray-500">
                      Dependencies enforce automatically
                    </span>
                  </div>

                  <div className="space-y-2">
                    {ALL_MODULES.map(mod => {
                      const isChecked = form.includedModules.includes(mod.key);
                      return (
                        <div
                          key={mod.key}
                          onClick={() => handleModuleToggle(mod.key)}
                          className={`p-3 rounded-xl border flex items-start gap-3 cursor-pointer transition ${
                            isChecked
                              ? 'bg-emerald-50/70 border-emerald-200'
                              : 'bg-white border-gray-200 hover:bg-gray-50'
                          }`}
                        >
                          <input
                            type="checkbox"
                            checked={isChecked}
                            onChange={() => {}} // handled by div click
                            className="mt-0.5 rounded text-emerald-600 focus:ring-emerald-500"
                          />
                          <div className="text-xs">
                            <span className="font-bold text-gray-900 block">{mod.name}</span>
                            <span className="text-gray-500">{mod.desc}</span>
                          </div>
                        </div>
                      );
                    })}
                  </div>
                </div>

                {/* Settings Toggles */}
                <div className="grid grid-cols-3 gap-3 pt-3 border-t border-gray-100 text-xs">
                  <label className="flex items-center gap-2 cursor-pointer p-2 rounded-lg hover:bg-gray-50 border border-gray-200">
                    <input
                      type="checkbox"
                      checked={form.isActive}
                      onChange={e => setForm({ ...form, isActive: e.target.checked })}
                      className="rounded text-emerald-600 focus:ring-emerald-500"
                    />
                    <span className="font-bold text-gray-800">Active</span>
                  </label>

                  <label className="flex items-center gap-2 cursor-pointer p-2 rounded-lg hover:bg-gray-50 border border-gray-200">
                    <input
                      type="checkbox"
                      checked={form.isPublic}
                      onChange={e => setForm({ ...form, isPublic: e.target.checked })}
                      className="rounded text-emerald-600 focus:ring-emerald-500"
                    />
                    <span className="font-bold text-gray-800">Public Page</span>
                  </label>

                  <label className="flex items-center gap-2 cursor-pointer p-2 rounded-lg hover:bg-gray-50 border border-gray-200">
                    <input
                      type="checkbox"
                      checked={form.isRecommended}
                      onChange={e => setForm({ ...form, isRecommended: e.target.checked })}
                      className="rounded text-emerald-600 focus:ring-emerald-500"
                    />
                    <span className="font-bold text-gray-800">Recommended</span>
                  </label>
                </div>

                <div className="pt-4 flex justify-end gap-3 border-t border-gray-100">
                  <Button type="button" variant="outline" onClick={() => setShowModal(false)}>
                    Cancel
                  </Button>
                  <Button type="submit" variant="primary" disabled={saving} className="bg-emerald-600 hover:bg-emerald-700 text-white">
                    {saving ? 'Saving...' : editingPlan ? 'Save Changes' : 'Create Plan'}
                  </Button>
                </div>
              </form>
            </div>
          </div>
        )}

        {/* Plan Impact Review & Apply Modal */}
        {impactModalOpen && (
          <div className="fixed inset-0 bg-gray-900/50 backdrop-blur-xs flex items-center justify-center z-50 p-4">
            <div className="bg-white rounded-2xl shadow-2xl w-full max-w-lg overflow-hidden animate-in fade-in">
              <div className="p-6 border-b border-gray-100 flex justify-between items-center bg-gray-50/70">
                <div>
                  <h2 className="text-lg font-bold text-gray-900">Sync Plan Changes</h2>
                  <p className="text-xs text-gray-500 mt-0.5">
                    Review and apply plan updates to restaurants inheriting default settings.
                  </p>
                </div>
                <button
                  onClick={() => setImpactModalOpen(false)}
                  className="p-1 rounded-lg text-gray-400 hover:text-gray-900 hover:bg-gray-100"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>

              <div className="p-6 space-y-4 max-h-[70vh] overflow-y-auto">
                {!impactSummary ? (
                  <div className="py-10 text-center text-gray-400">Loading impact summary...</div>
                ) : (
                  <>
                    <div className="p-4 bg-emerald-50 border border-emerald-200 rounded-xl text-xs space-y-1">
                      <p className="font-bold text-emerald-900 text-sm">
                        Plan: {impactSummary.planName}
                      </p>
                      <p className="text-emerald-700">
                        Total assigned restaurants: <strong>{impactSummary.assignedRestaurantsCount}</strong>
                      </p>
                    </div>

                    <div className="space-y-2">
                      <p className="text-xs font-bold text-gray-700 uppercase">Assigned Restaurants Impact:</p>
                      {impactSummary.affectedRestaurants.length === 0 ? (
                        <p className="text-xs text-gray-500 italic">No restaurants assigned to this plan yet.</p>
                      ) : (
                        <div className="space-y-2">
                          {impactSummary.affectedRestaurants.map(r => (
                            <div key={r.restaurantId} className="p-3 bg-gray-50 border border-gray-200 rounded-xl text-xs flex justify-between items-center">
                              <div>
                                <span className="font-bold text-gray-900">{r.restaurantName}</span>
                                <div className="text-[11px] text-gray-500 mt-0.5">
                                  Current: {r.currentModules.join(', ') || 'None'}
                                </div>
                              </div>
                              <Badge variant={r.hasChanges ? 'sky' : 'slate'} size="sm">
                                {r.hasChanges ? 'Will Update' : 'Unchanged'}
                              </Badge>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>

                    <p className="text-[11px] text-gray-500 leading-relaxed bg-amber-50 p-3 rounded-xl border border-amber-200 text-amber-800">
                      <strong>Note:</strong> Modules with restaurant-specific overrides (Always Enabled or Always Disabled) will remain intact. Only inherited plan defaults will update.
                    </p>
                  </>
                )}

                <div className="pt-4 flex justify-end gap-3 border-t border-gray-100">
                  <Button variant="outline" onClick={() => setImpactModalOpen(false)}>
                    Close
                  </Button>
                  <Button
                    variant="primary"
                    onClick={handleApplyToRestaurants}
                    disabled={applyingImpact || !impactSummary || impactSummary.assignedRestaurantsCount === 0}
                    className="bg-emerald-600 hover:bg-emerald-700 text-white"
                  >
                    {applyingImpact ? 'Applying...' : 'Apply Plan Changes'}
                  </Button>
                </div>
              </div>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
};
