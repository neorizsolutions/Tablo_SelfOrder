import { useSearchParams } from "react-router-dom";
import React, { useState, useEffect, useMemo } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { MenuCategory, MenuItem, StockAdjustmentLog } from '../../../services/api/adminApi';
import {
  Utensils,
  RefreshCw,
  Search,
  ToggleLeft,
  ToggleRight,
  Minus,
  Plus,
  SlidersHorizontal,
  History,
  AlertTriangle,
  PackageX,
  PackageCheck,
  Layers,
  Clock,
  X,
  CheckCircle2,
  AlertCircle,
  FileText,
} from 'lucide-react';

type FilterTab = 'low' | 'out' | 'all' | 'attention' | 'reserved' | 'untracked';

export const StockAvailabilityPage: React.FC = () => {
  const [categories, setCategories] = useState<MenuCategory[]>([]);
  const [items, setItems] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const [params] = useSearchParams();
  const stockFilter = params.get('filter');
  const [activeTab, setActiveTab] = useState<FilterTab>(stockFilter === 'low' || stockFilter === 'out' ? stockFilter : 'all');
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  // Adjustment Modal state
  const [adjustingItem, setAdjustingItem] = useState<MenuItem | null>(null);
  const [adjustMode, setAdjustMode] = useState<'add' | 'subtract' | 'set'>('add');
  const [adjustAmount, setAdjustAmount] = useState<string>('5');
  const [adjustReason, setAdjustReason] = useState<string>('Restock');
  const [adjustNotes, setAdjustNotes] = useState<string>('');
  const [submittingAdjustment, setSubmittingAdjustment] = useState(false);
  const [modalError, setModalError] = useState<string | null>(null);

  // History Modal state
  const [showHistoryModal, setShowHistoryModal] = useState(false);
  const [historyLogs, setHistoryLogs] = useState<StockAdjustmentLog[]>([]);
  const [historyLoading, setHistoryLoading] = useState(false);
  const [historyFilterItemId, setHistoryFilterItemId] = useState<string>('');

  const loadData = async () => {
    setLoading(true);
    setError(null);
    try {
      const [catRes, itemRes] = await Promise.all([
        adminApi.getCategories(),
        adminApi.getItems(),
      ]);
      if (catRes.succeeded && catRes.data) {
        setCategories(catRes.data.sort((a, b) => a.displayOrder - b.displayOrder));
      }
      if (itemRes.succeeded && itemRes.data) {
        setItems(itemRes.data.sort((a, b) => a.displayOrder - b.displayOrder));
      }
    } catch (err) {
      console.error(err);
      setError('Failed to retrieve inventory & stock data.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadData();
  }, []);

  const loadHistory = async (itemId?: string) => {
    setHistoryLoading(true);
    try {
      const res = await adminApi.getStockAdjustments(itemId || undefined);
      if (res.succeeded && res.data) {
        setHistoryLogs(res.data);
      }
    } catch (err) {
      console.error('Failed to load stock adjustments history:', err);
    } finally {
      setHistoryLoading(false);
    }
  };

  const openHistory = (itemId?: string) => {
    setHistoryFilterItemId(itemId || '');
    setShowHistoryModal(true);
    loadHistory(itemId);
  };

  const toggleAvailability = async (itemId: string, currentAvailable: boolean) => {
    setUpdatingId(itemId);
    try {
      const newStatus = !currentAvailable;
      const res = await adminApi.setItemAvailability(itemId, newStatus);
      if (res.succeeded) {
        setItems(prev => prev.map(item => (item.id === itemId ? { ...item, isAvailable: newStatus } : item)));
        showToast(`Item marked as ${newStatus ? 'available' : 'unavailable'}.`);
      } else {
        alert(res.message ?? 'Failed to update item availability.');
      }
    } catch (err) {
      console.error(err);
      alert('Network error updating availability.');
    } finally {
      setUpdatingId(null);
    }
  };

  const showToast = (msg: string) => {
    setSuccessMessage(msg);
    setTimeout(() => setSuccessMessage(null), 3500);
  };

  const handleQuickDelta = async (item: MenuItem, delta: number) => {
    setUpdatingId(item.id);
    const reason = delta > 0 ? 'Quick Restock' : 'Quick Adjustment';
    try {
      const res = await adminApi.adjustStock(item.id, { delta, reason });
      if (res.succeeded && res.data) {
        setItems(prev => prev.map(i => (i.id === item.id ? { ...i, ...res.data! } : i)));
        showToast(`Adjusted ${item.name} by ${delta > 0 ? `+${delta}` : delta}.`);
      } else {
        alert(res.message ?? 'Failed to adjust stock.');
      }
    } catch (err) {
      console.error(err);
      alert('Network error adjusting stock.');
    } finally {
      setUpdatingId(null);
    }
  };

  const openAdjustModal = (item: MenuItem) => {
    setAdjustingItem(item);
    setAdjustMode('add');
    setAdjustAmount('5');
    setAdjustReason('Restock');
    setAdjustNotes('');
    setModalError(null);
  };

  const handleSaveAdjustment = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!adjustingItem) return;

    const val = parseInt(adjustAmount, 10);
    if (isNaN(val) || val < 0) {
      setModalError('Please enter a valid positive number.');
      return;
    }

    let payload: { newQuantity?: number; delta?: number; reason: string; notes?: string };
    const onHand = adjustingItem.stockQuantity ?? 0;

    if (adjustMode === 'add') {
      if (val === 0) {
        setModalError('Add quantity must be greater than 0.');
        return;
      }
      payload = { delta: val, reason: adjustReason, notes: adjustNotes.trim() || undefined };
    } else if (adjustMode === 'subtract') {
      if (val === 0) {
        setModalError('Deduct quantity must be greater than 0.');
        return;
      }
      if (val > onHand) {
        setModalError(`Cannot deduct ${val} units. Only ${onHand} units on hand.`);
        return;
      }
      payload = { delta: -val, reason: adjustReason, notes: adjustNotes.trim() || undefined };
    } else {
      payload = { newQuantity: val, reason: adjustReason, notes: adjustNotes.trim() || undefined };
    }

    setSubmittingAdjustment(true);
    setModalError(null);

    try {
      const res = await adminApi.adjustStock(adjustingItem.id, payload);
      if (res.succeeded && res.data) {
        setItems(prev => prev.map(i => (i.id === adjustingItem.id ? { ...i, ...res.data! } : i)));
        setAdjustingItem(null);
        showToast(`Stock updated for ${adjustingItem.name}.`);
      } else {
        setModalError(res.message ?? 'Failed to update stock.');
      }
    } catch (err) {
      console.error(err);
      setModalError('Network error submitting stock adjustment.');
    } finally {
      setSubmittingAdjustment(false);
    }
  };

  // Metrics summary
  const metrics = useMemo(() => {
    let totalAvailable = 0;
    let totalOnHand = 0;
    let totalReserved = 0;
    let lowStockCount = 0;
    let soldOutCount = 0;
    let trackedCount = 0;
    let untrackedCount = 0;

    items.forEach(item => {
      if (item.stockTrackingEnabled) {
        trackedCount++;
        const onHand = item.stockQuantity ?? 0;
        const reserved = item.reservedQuantity ?? 0;
        const avail = item.availableQuantity !== undefined && item.availableQuantity !== null
          ? item.availableQuantity
          : Math.max(0, onHand - reserved);

        totalOnHand += onHand;
        totalReserved += reserved;
        if (item.isAvailable && item.isActive) totalAvailable += avail;

        if (avail <= 0 || !item.isAvailable || !item.isActive) {
          soldOutCount++;
        } else if (item.lowStockThreshold !== null && avail <= item.lowStockThreshold) {
          lowStockCount++;
        }
      } else {
        untrackedCount++;
        if (!item.isAvailable || !item.isActive) soldOutCount++;
      }
    });

    return {
      totalAvailable,
      totalOnHand,
      totalReserved,
      lowStockCount,
      soldOutCount,
      trackedCount,
      untrackedCount,
    };
  }, [items]);

  // Filtered Items
  const filteredItems = useMemo(() => {
    return items.filter(item => {
      // Search match
      const matchesSearch =
        item.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
        (item.description && item.description.toLowerCase().includes(searchQuery.toLowerCase()));
      if (!matchesSearch) return false;

      // Tab match
      if (activeTab === 'low' || activeTab === 'out') {
        if (!item.stockTrackingEnabled) return false;
        const available = item.availableQuantity ?? Math.max(0, (item.stockQuantity ?? 0) - (item.reservedQuantity ?? 0));
        return activeTab === 'out'
          ? available <= 0
          : item.isActive && item.isAvailable && available > 0 && item.lowStockThreshold != null && available <= item.lowStockThreshold;
      }
      if (activeTab === 'attention') {
        if (!item.isAvailable || !item.isActive) return true;
        if (!item.stockTrackingEnabled) return false;
        const avail = item.availableQuantity ?? Math.max(0, (item.stockQuantity ?? 0) - (item.reservedQuantity ?? 0));
        const isSoldOut = avail <= 0 || !item.isAvailable;
        const isLow = item.lowStockThreshold !== null && avail <= item.lowStockThreshold;
        return isSoldOut || isLow;
      }

      if (activeTab === 'reserved') {
        return (item.reservedQuantity ?? 0) > 0;
      }

      if (activeTab === 'untracked') {
        return !item.stockTrackingEnabled;
      }

      return true;
    });
  }, [items, searchQuery, activeTab]);

  return (
    <AppShell title="Stock & Food Availability">
      <div className="space-y-6">
        {/* Toast Notification */}
        {successMessage && (
          <div className="fixed bottom-6 right-6 z-50 bg-emerald-700 text-white px-4 py-3 rounded-xl shadow-xl flex items-center gap-2 border border-emerald-600 animate-in fade-in slide-in-from-bottom-3 duration-200">
            <CheckCircle2 className="w-5 h-5 text-emerald-200" />
            <span className="text-sm font-semibold">{successMessage}</span>
          </div>
        )}

        {/* Header Bar */}
        <div className="bg-white p-5 border border-gray-200 rounded-2xl shadow-sm flex flex-col lg:flex-row items-start lg:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2.5">
              <h2 className="text-lg font-bold text-gray-900 tracking-tight">Stock & Food Availability</h2>
              <Badge variant="emerald" size="sm">Service Ready</Badge>
            </div>
            <p className="text-xs text-gray-600 mt-1">
              Live stock availability, kitchen on-hand counts, active online reservations, and adjustment audit logs.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-3 w-full lg:w-auto">
            <div className="relative flex-1 sm:w-64">
              <Search className="w-4 h-4 text-gray-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                placeholder="Search food items..."
                value={searchQuery}
                onChange={e => setSearchQuery(e.target.value)}
                className="w-full pl-9 pr-4 py-2 bg-gray-50 text-xs text-gray-900 rounded-xl border border-gray-200 focus:outline-none focus:border-green-600 focus:bg-white transition-colors"
              />
            </div>

            <button
              onClick={() => openHistory()}
              className="flex items-center gap-1.5 px-3 py-2 bg-white hover:bg-gray-50 border border-gray-200 text-gray-700 text-xs font-bold rounded-xl shadow-xs transition-colors cursor-pointer"
              title="View stock adjustment audit history"
            >
              <History className="w-4 h-4 text-gray-500" />
              <span>Adjustment Log</span>
            </button>

            <button
              onClick={loadData}
              disabled={loading}
              className="p-2 bg-white hover:bg-gray-50 rounded-xl border border-gray-200 text-gray-600 hover:text-gray-900 transition-colors cursor-pointer shadow-xs"
              title="Refresh inventory"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin text-green-600' : ''}`} />
            </button>
          </div>
        </div>

        {/* Service Metric Cards */}
        <div className="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-5 gap-3.5">
          <div className="bg-white p-4 border border-gray-200 rounded-xl shadow-xs">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-gray-500">Available to Sell</span>
              <PackageCheck className="w-4 h-4 text-emerald-600" />
            </div>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="text-2xl font-black text-emerald-700">{metrics.totalAvailable}</span>
              <span className="text-[11px] text-gray-500 font-medium">units</span>
            </div>
            <p className="text-[10px] text-gray-400 mt-1">Tracked units available after checkout holds</p>
          </div>

          <div className="bg-white p-4 border border-gray-200 rounded-xl shadow-xs">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-gray-500">On-hand Stock</span>
              <Layers className="w-4 h-4 text-blue-600" />
            </div>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="text-2xl font-black text-gray-900">{metrics.totalOnHand}</span>
              <span className="text-[11px] text-gray-500 font-medium">units</span>
            </div>
            <p className="text-[10px] text-gray-400 mt-1">Tracked units in stock, including holds</p>
          </div>

          <div className="bg-white p-4 border border-gray-200 rounded-xl shadow-xs">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-gray-500">Reserved for Checkout</span>
              <Clock className="w-4 h-4 text-amber-600" />
            </div>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="text-2xl font-black text-amber-600">{metrics.totalReserved}</span>
              <span className="text-[11px] text-gray-500 font-medium">held</span>
            </div>
            <p className="text-[10px] text-gray-400 mt-1">Units held for pending online checkouts</p>
          </div>

          <div className="bg-white p-4 border border-gray-200 rounded-xl shadow-xs">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-gray-500">Low Stock</span>
              <AlertTriangle className="w-4 h-4 text-orange-600" />
            </div>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="text-2xl font-black text-orange-600">{metrics.lowStockCount}</span>
              <span className="text-[11px] text-gray-500 font-medium">items</span>
            </div>
            <p className="text-[10px] text-gray-400 mt-1">Sellable items at or below their low-stock threshold</p>
          </div>

          <div className="bg-white p-4 border border-gray-200 rounded-xl shadow-xs">
            <div className="flex items-center justify-between">
              <span className="text-xs font-semibold text-gray-500">Sold Out / Off</span>
              <PackageX className="w-4 h-4 text-rose-600" />
            </div>
            <div className="mt-2 flex items-baseline gap-2">
              <span className="text-2xl font-black text-rose-600">{metrics.soldOutCount}</span>
              <span className="text-[11px] text-gray-500 font-medium">items</span>
            </div>
            <p className="text-[10px] text-gray-400 mt-1">Tracked items with zero sellable units, plus items switched off</p>
          </div>
        </div>

        {(activeTab === "low" || activeTab === "out") && <h2 className="text-lg font-semibold">{activeTab === "low" ? "Low Stock Items" : "Out of Stock Items"}</h2>}
        {/* Filter Tabs */}
        <div className="flex items-center gap-2 border-b border-gray-200 pb-2">
          <button
            onClick={() => setActiveTab('all')}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer ${
              activeTab === 'all'
                ? 'bg-gray-900 text-white'
                : 'text-gray-600 hover:text-gray-900 hover:bg-gray-100'
            }`}
          >
            All Items ({items.length})
          </button>
          <button
            onClick={() => setActiveTab('attention')}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer flex items-center gap-1.5 ${
              activeTab === 'attention'
                ? 'bg-orange-600 text-white'
                : 'text-gray-600 hover:text-gray-900 hover:bg-gray-100'
            }`}
          >
            <AlertTriangle className="w-3.5 h-3.5" />
            <span>Low & Sold Out ({metrics.lowStockCount + metrics.soldOutCount})</span>
          </button>
          <button
            onClick={() => setActiveTab('reserved')}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer flex items-center gap-1.5 ${
              activeTab === 'reserved'
                ? 'bg-amber-600 text-white'
                : 'text-gray-600 hover:text-gray-900 hover:bg-gray-100'
            }`}
          >
            <Clock className="w-3.5 h-3.5" />
            <span>Active Reservations ({items.filter(i => (i.reservedQuantity ?? 0) > 0).length})</span>
          </button>
          <button
            onClick={() => setActiveTab('untracked')}
            className={`px-3 py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer ${
              activeTab === 'untracked'
                ? 'bg-gray-900 text-white'
                : 'text-gray-600 hover:text-gray-900 hover:bg-gray-100'
            }`}
          >
            Untracked ({metrics.untrackedCount})
          </button>
        </div>

        {error && (
          <div className="bg-rose-50 border border-rose-200 text-rose-700 p-4 rounded-xl text-sm flex items-center gap-2">
            <AlertCircle className="w-5 h-5 flex-shrink-0" />
            <span>{error}</span>
          </div>
        )}

        {/* Content View */}
        {loading ? (
          <div className="text-center py-16 bg-white border border-gray-200 rounded-2xl shadow-xs">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-green-600" />
            <p className="text-sm font-semibold text-gray-700">Loading catalog & inventory status...</p>
          </div>
        ) : categories.length === 0 ? (
          <div className="text-center py-16 bg-white border border-gray-200 rounded-2xl shadow-xs text-gray-500">
            <Utensils className="w-10 h-10 mx-auto mb-2.5 text-gray-400" />
            <p className="font-semibold text-sm">No menu categories created yet.</p>
          </div>
        ) : (
          <div className="space-y-8">
            {categories.map(category => {
              const catItems = filteredItems.filter(item => item.menuCategoryId === category.id);
              if (catItems.length === 0 && (searchQuery || activeTab !== 'all')) return null;

              return (
                <div key={category.id} className="space-y-3.5">
                  <div className="flex items-center gap-2.5 border-b border-gray-200 pb-2">
                    <h3 className="text-sm font-extrabold text-gray-900 uppercase tracking-wider">{category.name}</h3>
                    <Badge variant="slate" size="sm">{catItems.length} items</Badge>
                  </div>

                  {catItems.length === 0 ? (
                    <p className="text-xs text-gray-400 italic pl-1">No items match the current filter in this category.</p>
                  ) : (
                    <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-3.5">
                      {catItems.map(item => {
                        const isUpdating = updatingId === item.id;
                        const onHand = item.stockQuantity ?? 0;
                        const reserved = item.reservedQuantity ?? 0;
                        const avail = item.availableQuantity !== undefined && item.availableQuantity !== null
                          ? item.availableQuantity
                          : Math.max(0, onHand - reserved);

                        const isTracked = item.stockTrackingEnabled;
                        const isSoldOut = !item.isAvailable || !item.isActive || (isTracked && avail <= 0);
                        const isLow = isTracked && !isSoldOut && item.lowStockThreshold !== null && avail <= item.lowStockThreshold;

                        return (
                          <Card
                            key={item.id}
                            className={`bg-white border transition-all ${
                              isSoldOut
                                ? 'border-rose-200 bg-rose-50/20'
                                : isLow
                                ? 'border-amber-200 bg-amber-50/20'
                                : 'border-gray-200 hover:border-gray-300'
                            }`}
                          >
                            <CardContent className="p-4 space-y-3.5">
                              {/* Header: Title + Price + Badge */}
                              <div className="flex items-start justify-between gap-2">
                                <div className="min-w-0 flex-1">
                                  <p className="font-bold text-sm text-gray-900 truncate" title={item.name}>
                                    {item.name}
                                  </p>
                                  <p className="text-xs text-gray-500 font-semibold mt-0.5">
                                    ₹{item.price.toFixed(2)}
                                  </p>
                                </div>

                                <div>
                                  {!isTracked ? (
                                    <Badge variant="slate" size="sm">Untracked</Badge>
                                  ) : isSoldOut ? (
                                    <Badge variant="rose" size="sm">{!item.isAvailable || !item.isActive ? "Off" : "Sold Out"}</Badge>
                                  ) : isLow ? (
                                    <Badge variant="amber" size="sm">Low Stock ({avail})</Badge>
                                  ) : (
                                    <Badge variant="emerald" size="sm">{avail} Available</Badge>
                                  )}
                                </div>
                              </div>

                              {/* Stock Tracking Metrics Breakdown */}
                              {isTracked && (
                                <div className="grid grid-cols-3 gap-2 bg-gray-50 p-2.5 rounded-xl border border-gray-150 text-center">
                                  <div>
                                    <span className="block text-[10px] font-semibold text-gray-500 uppercase tracking-wider">Available</span>
                                    <span className={`text-base font-black ${avail <= 0 ? 'text-rose-600' : isLow ? 'text-amber-600' : 'text-emerald-700'}`}>
                                      {avail}
                                    </span>
                                  </div>
                                  <div className="border-x border-gray-200">
                                    <span className="block text-[10px] font-semibold text-gray-500 uppercase tracking-wider">On-Hand</span>
                                    <span className="text-base font-black text-gray-900">
                                      {onHand}
                                    </span>
                                  </div>
                                  <div>
                                    <span className="block text-[10px] font-semibold text-gray-500 uppercase tracking-wider">Reserved</span>
                                    <span className={`text-base font-black ${reserved > 0 ? 'text-amber-600' : 'text-gray-400'}`}>
                                      {reserved}
                                    </span>
                                  </div>
                                </div>
                              )}

                              {/* Availability Toggle + Adjustment Actions */}
                              <div className="flex items-center justify-between gap-2 pt-2 border-t border-gray-100">
                                <button
                                  onClick={() => toggleAvailability(item.id, item.isAvailable)}
                                  disabled={isUpdating}
                                  className={`flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-bold transition-all cursor-pointer ${
                                    item.isAvailable
                                      ? 'bg-emerald-50 text-emerald-700 border border-emerald-200 hover:bg-emerald-100'
                                      : 'bg-rose-50 text-rose-700 border border-rose-200 hover:bg-rose-100'
                                  }`}
                                  title="Toggle menu availability"
                                >
                                  {isUpdating ? (
                                    <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                                  ) : item.isAvailable ? (
                                    <><ToggleRight className="w-4 h-4 text-emerald-600" /> Available</>
                                  ) : (
                                    <><ToggleLeft className="w-4 h-4 text-rose-600" /> Unavailable</>
                                  )}
                                </button>

                                {isTracked && (
                                  <div className="flex items-center gap-1.5">
                                    {/* Quick minus */}
                                    <button
                                      onClick={() => handleQuickDelta(item, -1)}
                                      disabled={isUpdating || onHand <= 0}
                                      className="w-7 h-7 flex items-center justify-center rounded-lg bg-gray-100 hover:bg-gray-200 text-gray-700 border border-gray-300 disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed transition-colors"
                                      title="Quick -1 unit"
                                    >
                                      <Minus className="w-3.5 h-3.5" />
                                    </button>

                                    {/* Quick plus */}
                                    <button
                                      onClick={() => handleQuickDelta(item, 1)}
                                      disabled={isUpdating}
                                      className="w-7 h-7 flex items-center justify-center rounded-lg bg-gray-100 hover:bg-gray-200 text-gray-700 border border-gray-300 disabled:opacity-40 cursor-pointer transition-colors"
                                      title="Quick +1 unit"
                                    >
                                      <Plus className="w-3.5 h-3.5" />
                                    </button>

                                    {/* Adjust Modal button */}
                                    <button
                                      onClick={() => openAdjustModal(item)}
                                      disabled={isUpdating}
                                      className="flex items-center gap-1 px-2.5 py-1.5 text-xs font-bold text-gray-700 bg-white hover:bg-gray-50 border border-gray-300 rounded-lg shadow-2xs transition-colors cursor-pointer"
                                      title="Record stock adjustment (Restock, Spoilage, Physical Count)"
                                    >
                                      <SlidersHorizontal className="w-3.5 h-3.5 text-gray-500" />
                                      <span>Adjust</span>
                                    </button>
                                  </div>
                                )}
                              </div>
                            </CardContent>
                          </Card>
                        );
                      })}
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        )}

        {/* ── ADJUST STOCK MODAL ────────────────────────────────────────── */}
        {adjustingItem && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-xs p-4">
            <div className="bg-white rounded-2xl shadow-2xl border border-gray-200 max-w-md w-full overflow-hidden animate-in fade-in zoom-in-95 duration-150">
              <div className="p-5 border-b border-gray-100 flex items-center justify-between">
                <div>
                  <h3 className="text-base font-bold text-gray-900">Record Stock Adjustment</h3>
                  <p className="text-xs text-gray-500 mt-0.5">{adjustingItem.name}</p>
                </div>
                <button
                  onClick={() => setAdjustingItem(null)}
                  className="p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 cursor-pointer"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>

              <form onSubmit={handleSaveAdjustment} className="p-5 space-y-4">
                {modalError && (
                  <div className="bg-rose-50 border border-rose-200 text-rose-700 p-3 rounded-xl text-xs flex items-center gap-2">
                    <AlertCircle className="w-4 h-4 flex-shrink-0" />
                    <span>{modalError}</span>
                  </div>
                )}

                {/* Current Metrics Overview */}
                <div className="grid grid-cols-3 gap-2 bg-gray-50 p-3 rounded-xl border border-gray-200 text-center">
                  <div>
                    <span className="block text-[10px] font-bold text-gray-500 uppercase">On-Hand</span>
                    <span className="text-sm font-black text-gray-900">{adjustingItem.stockQuantity ?? 0}</span>
                  </div>
                  <div className="border-x border-gray-200">
                    <span className="block text-[10px] font-bold text-gray-500 uppercase">Reserved</span>
                    <span className="text-sm font-black text-amber-600">{adjustingItem.reservedQuantity ?? 0}</span>
                  </div>
                  <div>
                    <span className="block text-[10px] font-bold text-gray-500 uppercase">Available</span>
                    <span className="text-sm font-black text-emerald-700">
                      {adjustingItem.availableQuantity ?? Math.max(0, (adjustingItem.stockQuantity ?? 0) - (adjustingItem.reservedQuantity ?? 0))}
                    </span>
                  </div>
                </div>

                {/* Adjustment Mode Selection */}
                <div>
                  <label className="block text-xs font-bold text-gray-700 mb-1.5">Adjustment Type</label>
                  <div className="grid grid-cols-3 gap-1.5 bg-gray-100 p-1 rounded-xl">
                    <button
                      type="button"
                      onClick={() => {
                        setAdjustMode('add');
                        setAdjustReason('Restock');
                      }}
                      className={`py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer ${
                        adjustMode === 'add' ? 'bg-white text-emerald-700 shadow-xs' : 'text-gray-600 hover:text-gray-900'
                      }`}
                    >
                      + Restock
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        setAdjustMode('subtract');
                        setAdjustReason('Waste / Spoilage');
                      }}
                      className={`py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer ${
                        adjustMode === 'subtract' ? 'bg-white text-rose-700 shadow-xs' : 'text-gray-600 hover:text-gray-900'
                      }`}
                    >
                      - Deduct
                    </button>
                    <button
                      type="button"
                      onClick={() => {
                        setAdjustMode('set');
                        setAdjustReason('Count Correction');
                      }}
                      className={`py-1.5 text-xs font-bold rounded-lg transition-colors cursor-pointer ${
                        adjustMode === 'set' ? 'bg-white text-blue-700 shadow-xs' : 'text-gray-600 hover:text-gray-900'
                      }`}
                    >
                      = Set Exact
                    </button>
                  </div>
                </div>

                {/* Quantity Input */}
                <div>
                  <label className="block text-xs font-bold text-gray-700 mb-1">
                    {adjustMode === 'add'
                      ? 'Units to Add (+)'
                      : adjustMode === 'subtract'
                      ? 'Units to Deduct (-)'
                      : 'New Exact Physical Count (=)'}
                  </label>
                  <input
                    type="number"
                    min={0}
                    value={adjustAmount}
                    onChange={e => setAdjustAmount(e.target.value)}
                    required
                    className="w-full px-3.5 py-2 bg-gray-50 border border-gray-300 rounded-xl text-sm font-bold text-gray-900 focus:outline-none focus:border-green-600 focus:bg-white"
                  />
                </div>

                {/* Reason Dropdown */}
                <div>
                  <label className="block text-xs font-bold text-gray-700 mb-1">Reason for Adjustment</label>
                  <select
                    value={adjustReason}
                    onChange={e => setAdjustReason(e.target.value)}
                    className="w-full px-3 py-2 bg-gray-50 border border-gray-300 rounded-xl text-xs font-bold text-gray-900 focus:outline-none focus:border-green-600 focus:bg-white"
                  >
                    <option value="Restock">Restock / Supplier Delivery</option>
                    <option value="Count Correction">Count Correction / Physical Count</option>
                    <option value="Waste / Spoilage">Waste / Spoilage / Expired</option>
                    <option value="Damaged">Damaged / Broken / Dropped</option>
                    <option value="Return / Cancellation">Return / Order Cancellation</option>
                    <option value="Kitchen Usage">Kitchen Prep / Internal Usage</option>
                    <option value="Other">Other (specify in notes)</option>
                  </select>
                </div>

                {/* Notes Input */}
                <div>
                  <label className="block text-xs font-bold text-gray-700 mb-1">Notes / Invoice Ref (Optional)</label>
                  <input
                    type="text"
                    placeholder="e.g. Morning batch, delivery invoice #1042"
                    value={adjustNotes}
                    onChange={e => setAdjustNotes(e.target.value)}
                    className="w-full px-3.5 py-2 bg-gray-50 border border-gray-300 rounded-xl text-xs text-gray-900 focus:outline-none focus:border-green-600 focus:bg-white"
                  />
                </div>

                {/* Live Preview Calculation */}
                {(() => {
                  const onHand = adjustingItem.stockQuantity ?? 0;
                  const reserved = adjustingItem.reservedQuantity ?? 0;
                  const amt = parseInt(adjustAmount, 10) || 0;
                  let nextOnHand = onHand;
                  if (adjustMode === 'add') nextOnHand = onHand + amt;
                  else if (adjustMode === 'subtract') nextOnHand = Math.max(0, onHand - amt);
                  else if (adjustMode === 'set') nextOnHand = amt;
                  const nextAvail = Math.max(0, nextOnHand - reserved);

                  return (
                    <div className="bg-emerald-50 border border-emerald-200 p-2.5 rounded-xl text-xs flex items-center justify-between text-emerald-800">
                      <span>Resulting On-Hand: <strong>{nextOnHand}</strong></span>
                      <span>Resulting Available: <strong>{nextAvail}</strong></span>
                    </div>
                  );
                })()}

                {/* Modal Actions */}
                <div className="flex items-center justify-end gap-2.5 pt-3 border-t border-gray-100">
                  <button
                    type="button"
                    onClick={() => setAdjustingItem(null)}
                    disabled={submittingAdjustment}
                    className="px-4 py-2 text-xs font-bold text-gray-600 hover:text-gray-900 bg-gray-100 hover:bg-gray-200 rounded-xl transition-colors cursor-pointer"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    disabled={submittingAdjustment}
                    className="flex items-center gap-1.5 px-4 py-2 text-xs font-bold text-white bg-green-700 hover:bg-green-800 rounded-xl shadow-xs transition-colors cursor-pointer disabled:opacity-60"
                  >
                    {submittingAdjustment && <RefreshCw className="w-3.5 h-3.5 animate-spin" />}
                    <span>Confirm Adjustment</span>
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}

        {/* ── STOCK ADJUSTMENT AUDIT LOG MODAL ───────────────────────────── */}
        {showHistoryModal && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 backdrop-blur-xs p-4">
            <div className="bg-white rounded-2xl shadow-2xl border border-gray-200 max-w-2xl w-full max-h-[85vh] flex flex-col overflow-hidden animate-in fade-in zoom-in-95 duration-150">
              <div className="p-5 border-b border-gray-100 flex items-center justify-between">
                <div className="flex items-center gap-2">
                  <History className="w-5 h-5 text-gray-700" />
                  <h3 className="text-base font-bold text-gray-900">Stock Adjustment Audit Log</h3>
                </div>
                <div className="flex items-center gap-2">
                  <button
                    onClick={() => loadHistory(historyFilterItemId)}
                    disabled={historyLoading}
                    className="p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 cursor-pointer"
                    title="Refresh logs"
                  >
                    <RefreshCw className={`w-4 h-4 ${historyLoading ? 'animate-spin text-green-600' : ''}`} />
                  </button>
                  <button
                    onClick={() => setShowHistoryModal(false)}
                    className="p-1.5 rounded-lg text-gray-400 hover:text-gray-600 hover:bg-gray-100 cursor-pointer"
                  >
                    <X className="w-5 h-5" />
                  </button>
                </div>
              </div>

              {/* Filter by Item */}
              <div className="px-5 py-3 bg-gray-50 border-b border-gray-100 flex items-center justify-between gap-3">
                <span className="text-xs font-semibold text-gray-600">Filter by Item:</span>
                <select
                  value={historyFilterItemId}
                  onChange={e => {
                    const id = e.target.value;
                    setHistoryFilterItemId(id);
                    loadHistory(id);
                  }}
                  className="px-3 py-1 bg-white border border-gray-200 rounded-lg text-xs font-medium text-gray-800 focus:outline-none focus:border-green-600"
                >
                  <option value="">All Menu Items</option>
                  {items.map(i => (
                    <option key={i.id} value={i.id}>{i.name}</option>
                  ))}
                </select>
              </div>

              {/* Log List */}
              <div className="p-5 overflow-y-auto space-y-3 flex-1">
                {historyLoading ? (
                  <div className="text-center py-12 text-gray-500">
                    <RefreshCw className="w-6 h-6 animate-spin mx-auto mb-2 text-green-600" />
                    <p className="text-xs font-semibold">Loading audit entries...</p>
                  </div>
                ) : historyLogs.length === 0 ? (
                  <div className="text-center py-12 text-gray-400">
                    <FileText className="w-8 h-8 mx-auto mb-2 text-gray-300" />
                    <p className="text-xs font-semibold">No stock adjustments recorded yet.</p>
                  </div>
                ) : (
                  historyLogs.map(log => (
                    <div
                      key={log.id}
                      className="p-3.5 bg-gray-50 rounded-xl border border-gray-200 flex flex-col sm:flex-row items-start sm:items-center justify-between gap-3"
                    >
                      <div className="space-y-1">
                        <div className="flex items-center gap-2">
                          <span className="font-bold text-sm text-gray-900">{log.itemName}</span>
                          <span className={`px-2 py-0.5 rounded text-[11px] font-black ${
                            log.delta > 0
                              ? 'bg-emerald-100 text-emerald-800'
                              : log.delta < 0
                              ? 'bg-rose-100 text-rose-800'
                              : 'bg-gray-200 text-gray-800'
                          }`}>
                            {log.delta > 0 ? `+${log.delta}` : log.delta}
                          </span>
                          <span className="text-xs font-bold text-gray-500">
                            ({log.previousQuantity} → {log.newQuantity})
                          </span>
                        </div>
                        <div className="flex flex-wrap items-center gap-2 text-xs text-gray-500">
                          <span className="font-semibold text-gray-700 bg-white px-2 py-0.5 rounded border border-gray-200">
                            {log.reason}
                          </span>
                          {log.notes && <span className="italic text-gray-600">"{log.notes}"</span>}
                        </div>
                      </div>

                      <div className="text-left sm:text-right text-[11px] text-gray-400 space-y-0.5">
                        <p className="font-semibold text-gray-600">By {log.actorRole}</p>
                        <p>{new Date(log.timestampUtc).toLocaleString()}</p>
                      </div>
                    </div>
                  ))
                )}
              </div>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
};
