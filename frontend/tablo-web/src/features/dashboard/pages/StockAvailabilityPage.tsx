import React, { useState, useEffect } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { MenuCategory, MenuItem } from '../../../services/api/adminApi';
import {
  Utensils,
  RefreshCw,
  Search,
  ToggleLeft,
  ToggleRight,
  Minus,
  Plus,
} from 'lucide-react';

export const StockAvailabilityPage: React.FC = () => {
  const [categories, setCategories] = useState<MenuCategory[]>([]);
  const [items, setItems] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const [updatingId, setUpdatingId] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [editingQty, setEditingQty] = useState<Record<string, string>>({});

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
      setError('Failed to retrieve food items database.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => { loadData(); }, []);

  const toggleAvailability = async (itemId: string, currentAvailable: boolean) => {
    setUpdatingId(itemId);
    try {
      const newStatus = !currentAvailable;
      const res = await adminApi.setItemAvailability(itemId, newStatus);
      if (res.succeeded) {
        setItems(prev => prev.map(item => (item.id === itemId ? { ...item, isAvailable: newStatus } : item)));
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

  const saveStock = async (item: MenuItem, newQty: number) => {
    setUpdatingId(item.id);
    try {
      const res = await adminApi.updateItem(item.id, {
        menuCategoryId: item.menuCategoryId,
        name: item.name,
        description: item.description ?? undefined,
        price: item.price,
        isAvailable: item.isAvailable,
        isActive: true,
        displayOrder: item.displayOrder,
        stockTrackingEnabled: item.stockTrackingEnabled,
        stockQuantity: newQty,
        lowStockThreshold: item.lowStockThreshold,
      });
      if (res.succeeded && res.data) {
        setItems(prev => prev.map(i => i.id === item.id ? res.data! : i));
      } else {
        alert(res.message ?? 'Failed to update stock.');
      }
    } catch (err) {
      console.error(err);
      alert('Network error updating stock.');
    } finally {
      setUpdatingId(null);
    }
  };

  const adjustStock = async (item: MenuItem, delta: number) => {
    const currentQty = item.stockQuantity ?? 0;
    const newQty = Math.max(0, currentQty + delta);
    await saveStock(item, newQty);
  };

  const saveStockFromInput = async (item: MenuItem) => {
    const raw = editingQty[item.id];
    if (raw === undefined) return;
    const parsed = parseInt(raw);
    setEditingQty(prev => { const n = { ...prev }; delete n[item.id]; return n; });
    if (!isNaN(parsed) && parsed >= 0) {
      await saveStock(item, parsed);
    }
  };

  const getStockBadge = (item: MenuItem): { label: string; variant: 'rose' | 'amber' | 'emerald' | 'slate' } => {
    if (!item.stockTrackingEnabled) return { label: 'Tracking OFF', variant: 'slate' };
    const qty = item.stockQuantity ?? 0;
    if (qty <= 0) return { label: 'Sold Out', variant: 'rose' };
    if (item.lowStockThreshold !== null && qty <= item.lowStockThreshold) return { label: `Low Stock — ${qty}`, variant: 'amber' };
    return { label: `${qty} in stock`, variant: 'emerald' };
  };

  const filteredItems = items.filter(item =>
    item.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
    (item.description && item.description.toLowerCase().includes(searchQuery.toLowerCase()))
  );

  return (
    <AppShell title="Stock & Food Availability">
      <div className="space-y-6">
        <div className="bg-slate-900/60 p-4 border border-slate-800 rounded-2xl flex flex-col sm:flex-row items-center justify-between gap-4 select-none">
          <div>
            <h2 className="text-sm font-bold text-slate-200">Stock Availability</h2>
            <p className="text-xs text-slate-400 mt-0.5">Toggle availability and adjust stock counts in real-time.</p>
          </div>
          <div className="flex items-center gap-3 w-full sm:w-auto">
            <div className="relative flex-1 sm:w-64">
              <Search className="w-4 h-4 text-slate-500 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                placeholder="Search food items..."
                value={searchQuery}
                onChange={e => setSearchQuery(e.target.value)}
                className="w-full pl-9 pr-4 py-1.5 bg-slate-950/60 text-xs text-slate-200 rounded-xl border border-slate-800 focus:outline-none focus:border-amber-500"
              />
            </div>
            <button onClick={loadData} disabled={loading} className="p-2 bg-slate-950/60 hover:bg-slate-850 rounded-xl border border-slate-800 text-slate-400 hover:text-slate-200 cursor-pointer">
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
            </button>
          </div>
        </div>

        {error && (
          <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-4 rounded-xl text-sm">{error}</div>
        )}

        {loading ? (
          <div className="text-center py-12 text-slate-500 text-sm">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-amber-500" />
            Loading menu categories...
          </div>
        ) : categories.length === 0 ? (
          <div className="text-center py-16 bg-slate-900/20 border border-slate-900 rounded-2xl text-slate-500">
            <Utensils className="w-10 h-10 mx-auto mb-2.5 text-slate-650" />
            <p className="font-semibold text-sm">No menu categories created yet.</p>
          </div>
        ) : (
          <div className="space-y-8">
            {categories.map(category => {
              const catItems = filteredItems.filter(item => item.menuCategoryId === category.id);
              if (catItems.length === 0 && searchQuery) return null;

              return (
                <div key={category.id} className="space-y-3">
                  <div className="flex items-center gap-2 border-b border-slate-800 pb-2">
                    <h3 className="text-sm font-extrabold text-slate-200 uppercase tracking-wider">{category.name}</h3>
                    <Badge variant="slate" size="sm">{catItems.length} items</Badge>
                  </div>

                  {catItems.length === 0 ? (
                    <p className="text-xs text-slate-500 italic pl-1">No items listed in this category.</p>
                  ) : (
                    <div className="grid grid-cols-1 lg:grid-cols-2 gap-3">
                      {catItems.map(item => {
                        const stock = getStockBadge(item);
                        const isUpdating = updatingId === item.id;
                        const qty = item.stockQuantity ?? 0;
                        const isEditingQty = editingQty[item.id] !== undefined;

                        return (
                          <Card key={item.id} className="bg-slate-950/40 border-slate-800/80 hover:border-slate-700 transition-all select-none">
                            <CardContent className="p-4 space-y-3">
                              {/* Name + stock badge */}
                              <div className="flex items-start justify-between gap-2">
                                <div className="min-w-0">
                                  <p className="font-bold text-sm text-slate-200 truncate">{item.name}</p>
                                  <p className="text-xs text-slate-400 font-semibold mt-0.5">₹{item.price.toFixed(2)}</p>
                                </div>
                                <Badge variant={stock.variant} size="sm">{stock.label}</Badge>
                              </div>

                              {/* Availability toggle + qty controls */}
                              <div className="flex items-center justify-between gap-3 pt-2 border-t border-slate-800/60">
                                <button
                                  onClick={() => toggleAvailability(item.id, item.isAvailable)}
                                  disabled={isUpdating}
                                  className={`flex items-center gap-1.5 px-2.5 py-1.5 rounded-lg text-xs font-bold transition-all cursor-pointer ${
                                    item.isAvailable
                                      ? 'bg-emerald-500/10 text-emerald-400 border border-emerald-500/20'
                                      : 'bg-rose-500/10 text-rose-400 border border-rose-500/20'
                                  }`}
                                >
                                  {isUpdating ? (
                                    <RefreshCw className="w-3.5 h-3.5 animate-spin" />
                                  ) : item.isAvailable ? (
                                    <><ToggleRight className="w-4 h-4" /> Available</>
                                  ) : (
                                    <><ToggleLeft className="w-4 h-4" /> Unavailable</>
                                  )}
                                </button>

                                {item.stockTrackingEnabled && (
                                  <div className="flex items-center gap-1">
                                    <button
                                      onClick={() => adjustStock(item, -1)}
                                      disabled={isUpdating || qty <= 0}
                                      className="w-7 h-7 flex items-center justify-center rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 disabled:opacity-40 cursor-pointer disabled:cursor-not-allowed transition-colors"
                                    >
                                      <Minus className="w-3 h-3" />
                                    </button>
                                    {isEditingQty ? (
                                      <input
                                        type="number"
                                        min={0}
                                        value={editingQty[item.id]}
                                        onChange={e => setEditingQty(prev => ({ ...prev, [item.id]: e.target.value }))}
                                        onBlur={() => saveStockFromInput(item)}
                                        onKeyDown={e => {
                                          if (e.key === 'Enter') (e.target as HTMLInputElement).blur();
                                          if (e.key === 'Escape') { setEditingQty(prev => { const n = { ...prev }; delete n[item.id]; return n; }); }
                                        }}
                                        autoFocus
                                        className="w-14 text-center text-xs font-bold text-slate-200 bg-slate-900 border border-amber-500 rounded-lg py-1 focus:outline-none"
                                      />
                                    ) : (
                                      <button
                                        onClick={() => setEditingQty(prev => ({ ...prev, [item.id]: qty.toString() }))}
                                        title="Click to set exact quantity"
                                        className="w-14 text-center text-xs font-bold text-slate-200 bg-slate-900 border border-slate-700 rounded-lg py-1 hover:border-amber-500 transition-colors cursor-pointer"
                                      >
                                        {isUpdating ? <RefreshCw className="w-3 h-3 animate-spin mx-auto" /> : qty}
                                      </button>
                                    )}
                                    <button
                                      onClick={() => adjustStock(item, 1)}
                                      disabled={isUpdating}
                                      className="w-7 h-7 flex items-center justify-center rounded-lg bg-slate-800 hover:bg-slate-700 text-slate-300 border border-slate-700 disabled:opacity-40 cursor-pointer transition-colors"
                                    >
                                      <Plus className="w-3 h-3" />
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
      </div>
    </AppShell>
  );
};