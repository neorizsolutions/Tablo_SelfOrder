import React, { useState, useEffect, useCallback, useRef } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { MenuCategory, MenuItem } from '../../../services/api/adminApi';
import QRCode from 'react-qr-code';
import {
  QrCode,
  Printer,
  Copy,
  Check,
  ExternalLink,
  Plus,
  Trash2,
  Edit,
  Utensils,
  Image as ImageIcon,
  RefreshCw,
  FolderPlus,
  X,
  Info
} from 'lucide-react';

export const DigitalMenuManagementPage: React.FC = () => {
  const [categories, setCategories] = useState<MenuCategory[]>([]);
  const [items, setItems] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Restaurant QR State
  const [qrToken, setQrToken] = useState<string>('');
  const [restaurantName, setRestaurantName] = useState<string>('');
  const [currency, setCurrency] = useState<string>('INR');
  const [copied, setCopied] = useState(false);

  // Modals & Form State
  const [showCategoryModal, setShowCategoryModal] = useState(false);
  const [categoryName, setCategoryName] = useState('');
  const [categoryDesc, setCategoryDesc] = useState('');
  const [categoryOrder, setCategoryOrder] = useState('1');
  const [editingCategoryId, setEditingCategoryId] = useState<string | null>(null);

  const [showItemModal, setShowItemModal] = useState(false);
  const [itemName, setItemName] = useState('');
  const [itemDesc, setItemDesc] = useState('');
  const [itemPrice, setItemPrice] = useState('');
  const [itemCategoryId, setItemCategoryId] = useState('');
  const [itemOrder, setItemOrder] = useState('1');
  const [itemImage, setItemImage] = useState<string | null>(null);
  const [newItemImageFile, setNewItemImageFile] = useState<File | null>(null);
  const [editingItemId, setEditingItemId] = useState<string | null>(null);
  const [uploadingImage, setUploadingImage] = useState(false);
  const [saving, setSaving] = useState(false);

  const printAreaRef = useRef<HTMLDivElement>(null);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [settingsRes, profileRes, catRes, itemRes] = await Promise.all([
        adminApi.getSettings(),
        adminApi.getProfile(),
        adminApi.getCategories(),
        adminApi.getItems(),
      ]);

      if (settingsRes.succeeded && settingsRes.data) {
        setQrToken(settingsRes.data.qrToken || '');
        setCurrency(settingsRes.data.currency || 'INR');
      }
      if (profileRes.succeeded && profileRes.data) {
        setRestaurantName(profileRes.data.name || '');
      }
      if (catRes.succeeded && catRes.data) {
        setCategories(catRes.data.sort((a, b) => a.displayOrder - b.displayOrder));
      }
      if (itemRes.succeeded && itemRes.data) {
        setItems(itemRes.data.sort((a, b) => a.displayOrder - b.displayOrder));
      }
    } catch {
      setError('Failed to load digital menu data.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const digitalMenuUrl = qrToken ? `${window.location.origin}/digital-menu/${qrToken}` : '';

  const handleCopyLink = () => {
    if (!digitalMenuUrl) return;
    navigator.clipboard.writeText(digitalMenuUrl);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  const handlePrint = () => {
    window.print();
  };

  // Toggle item availability
  const handleToggleAvailability = async (item: MenuItem) => {
    try {
      const updatedAvailability = !item.isAvailable;
      const res = await adminApi.updateItem(item.id, {
        name: item.name,
        description: item.description || undefined,
        price: item.price,
        menuCategoryId: item.menuCategoryId,
        displayOrder: item.displayOrder,
        isAvailable: updatedAvailability,
        isActive: item.isActive,
        stockTrackingEnabled: item.stockTrackingEnabled,
        stockQuantity: item.stockQuantity || undefined,
        lowStockThreshold: item.lowStockThreshold || undefined,
      });

      if (res.succeeded && res.data) {
        setItems(prev => prev.map(i => i.id === item.id ? { ...i, isAvailable: updatedAvailability } : i));
      } else {
        alert(res.message || 'Failed to update item availability.');
      }
    } catch {
      alert('Error changing availability status.');
    }
  };

  // Category Modal Handlers
  const closeCategoryModal = () => {
    setShowCategoryModal(false);
    setEditingCategoryId(null);
    setCategoryName('');
    setCategoryDesc('');
    setCategoryOrder('1');
  };

  const openEditCategory = (cat: MenuCategory) => {
    setEditingCategoryId(cat.id);
    setCategoryName(cat.name);
    setCategoryDesc(cat.description || '');
    setCategoryOrder(cat.displayOrder.toString());
    setShowCategoryModal(true);
  };

  const handleCategorySubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!categoryName.trim() || saving) return;
    setSaving(true);
    try {
      if (editingCategoryId) {
        const res = await adminApi.updateCategory(editingCategoryId, {
          name: categoryName.trim(),
          description: categoryDesc.trim() || undefined,
          displayOrder: parseInt(categoryOrder) || 1,
        });
        if (res.succeeded && res.data) {
          setCategories(prev => prev.map(c => c.id === editingCategoryId ? res.data! : c).sort((a, b) => a.displayOrder - b.displayOrder));
          closeCategoryModal();
        } else {
          alert(res.message || 'Failed to update category.');
        }
      } else {
        const res = await adminApi.createCategory({
          name: categoryName.trim(),
          description: categoryDesc.trim() || undefined,
          displayOrder: parseInt(categoryOrder) || (categories.length + 1),
        });
        if (res.succeeded && res.data) {
          setCategories(prev => [...prev, res.data!].sort((a, b) => a.displayOrder - b.displayOrder));
          closeCategoryModal();
        } else {
          alert(res.message || 'Failed to create category.');
        }
      }
    } catch {
      alert('Error saving category.');
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteCategory = async (id: string, name: string) => {
    const hasItems = items.some(i => i.menuCategoryId === id);
    if (hasItems) {
      alert(`Cannot delete '${name}' because it contains items. Move or delete the items first.`);
      return;
    }
    if (!window.confirm(`Are you sure you want to delete category '${name}'?`)) return;

    try {
      const res = await adminApi.deleteCategory(id);
      if (res.succeeded) {
        setCategories(prev => prev.filter(c => c.id !== id));
      } else {
        alert(res.message || 'Failed to delete category.');
      }
    } catch {
      alert('Error deleting category.');
    }
  };

  // Item Modal Handlers
  const closeItemModal = () => {
    setShowItemModal(false);
    setEditingItemId(null);
    setItemName('');
    setItemDesc('');
    setItemPrice('');
    setItemCategoryId('');
    setItemOrder('1');
    setItemImage(null);
    setNewItemImageFile(null);
  };

  const openAddItem = (categoryId?: string) => {
    closeItemModal();
    if (categoryId) setItemCategoryId(categoryId);
    else if (categories.length > 0) setItemCategoryId(categories[0].id);
    setShowItemModal(true);
  };

  const openEditItem = (item: MenuItem) => {
    setEditingItemId(item.id);
    setItemName(item.name);
    setItemDesc(item.description || '');
    setItemPrice(item.price.toString());
    setItemCategoryId(item.menuCategoryId);
    setItemOrder(item.displayOrder.toString());
    setItemImage(item.image || null);
    setNewItemImageFile(null);
    setShowItemModal(true);
  };

  const handleItemSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!itemName.trim() || !itemPrice || !itemCategoryId || saving) return;
    setSaving(true);
    try {
      const priceNum = parseFloat(itemPrice);
      if (isNaN(priceNum) || priceNum < 0) {
        alert('Please enter a valid price.');
        setSaving(false);
        return;
      }

      let updatedItem: MenuItem | null = null;

      if (editingItemId) {
        const existing = items.find(i => i.id === editingItemId);
        const res = await adminApi.updateItem(editingItemId, {
          name: itemName.trim(),
          description: itemDesc.trim() || undefined,
          price: priceNum,
          menuCategoryId: itemCategoryId,
          displayOrder: parseInt(itemOrder) || 1,
          isAvailable: existing?.isAvailable ?? true,
          isActive: existing?.isActive ?? true,
          stockTrackingEnabled: existing?.stockTrackingEnabled ?? false,
          stockQuantity: existing?.stockQuantity || undefined,
          lowStockThreshold: existing?.lowStockThreshold || undefined,
        });
        if (res.succeeded && res.data) {
          updatedItem = res.data;
        } else {
          alert(res.message || 'Failed to update item.');
          setSaving(false);
          return;
        }
      } else {
        const res = await adminApi.createItem({
          name: itemName.trim(),
          description: itemDesc.trim() || undefined,
          price: priceNum,
          menuCategoryId: itemCategoryId,
          displayOrder: parseInt(itemOrder) || 1,
        });
        if (res.succeeded && res.data) {
          updatedItem = res.data;
        } else {
          alert(res.message || 'Failed to create item.');
          setSaving(false);
          return;
        }
      }

      // Handle image upload if a file was selected
      if (updatedItem && newItemImageFile) {
        setUploadingImage(true);
        const imgRes = await adminApi.uploadItemImage(updatedItem.id, newItemImageFile);
        if (imgRes.succeeded && imgRes.data) {
          updatedItem = imgRes.data;
        }
        setUploadingImage(false);
      }

      if (updatedItem) {
        setItems(prev => {
          const filtered = prev.filter(i => i.id !== updatedItem!.id);
          return [...filtered, updatedItem!].sort((a, b) => a.displayOrder - b.displayOrder);
        });
        closeItemModal();
      }
    } catch {
      alert('Error saving menu item.');
    } finally {
      setSaving(false);
      setUploadingImage(false);
    }
  };

  const handleDeleteItem = async (id: string, name: string) => {
    if (!window.confirm(`Are you sure you want to delete '${name}'?`)) return;
    try {
      const res = await adminApi.deleteItem(id);
      if (res.succeeded) {
        setItems(prev => prev.filter(i => i.id !== id));
      } else {
        alert(res.message || 'Failed to delete item.');
      }
    } catch {
      alert('Error deleting item.');
    }
  };

  return (
    <AppShell>
      <div className="space-y-8 max-w-6xl mx-auto pb-12">
        {/* Header */}
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
          <div>
            <h1 className="text-2xl font-bold tracking-tight text-slate-900 flex items-center gap-2">
              <QrCode className="w-6 h-6 text-sky-600" />
              QR Digital Menu
            </h1>
            <p className="text-slate-500 text-sm">
              Manage your contactless digital menu and download printable QR codes for customer tables.
            </p>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={loadData}
              disabled={loading}
              className="inline-flex items-center gap-1.5 px-3 py-2 text-sm font-medium text-slate-700 bg-white border border-slate-200 rounded-lg hover:bg-slate-50 transition"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
              Refresh
            </button>
            {qrToken && (
              <a
                href={`/digital-menu/${qrToken}?preview=true`}
                target="_blank"
                rel="noreferrer"
                className="inline-flex items-center gap-1.5 px-3 py-2 text-sm font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-700 shadow-sm transition"
              >
                <ExternalLink className="w-4 h-4" />
                Preview Menu
              </a>
            )}
          </div>
        </div>

        {error && (
          <div className="p-4 bg-rose-50 border border-rose-200 rounded-xl text-rose-700 text-sm">
            {error}
          </div>
        )}

        {/* Section 1: Printable QR Code Card */}
        <Card className="border border-slate-200 shadow-sm overflow-hidden">
          <div className="grid grid-cols-1 md:grid-cols-3 divide-y md:divide-y-0 md:divide-x divide-slate-100">
            {/* Left 2 Cols: Details & Actions */}
            <div className="p-6 md:col-span-2 flex flex-col justify-between space-y-6">
              <div>
                <Badge variant="slate" className="mb-2 bg-sky-50 text-sky-700 border-sky-200">
                  Contactless Digital Menu
                </Badge>
                <h2 className="text-xl font-bold text-slate-900 mb-2">
                  Permanent QR Code for {restaurantName || 'Your Restaurant'}
                </h2>
                <p className="text-sm text-slate-600 leading-relaxed">
                  Customers scan this QR code with their mobile cameras to view your digital menu without needing to install an app or log in.
                </p>

                <div className="mt-4 p-3.5 bg-amber-50/70 border border-amber-200/60 rounded-xl flex items-start gap-3 text-xs text-amber-800">
                  <Info className="w-5 h-5 text-amber-600 shrink-0 mt-0.5" />
                  <div>
                    <strong className="font-semibold block mb-0.5">Printed QR Code Never Changes</strong>
                    You can freely add, modify, reorder, or mark items as unavailable at any time. All updates are published immediately to your digital menu without needing to reprint this QR code. Customers who scan or refresh will see the updated menu.
                  </div>
                </div>
              </div>

              {/* Action Buttons */}
              <div className="space-y-3 pt-2">
                <div className="flex flex-wrap items-center gap-3">
                  <button
                    onClick={handlePrint}
                    className="inline-flex items-center gap-2 px-4 py-2.5 text-sm font-semibold text-white bg-slate-900 hover:bg-slate-800 rounded-xl shadow-sm transition"
                  >
                    <Printer className="w-4 h-4" />
                    Print Table Standee
                  </button>

                  <button
                    onClick={handleCopyLink}
                    className="inline-flex items-center gap-2 px-4 py-2.5 text-sm font-semibold text-slate-700 bg-white border border-slate-200 hover:bg-slate-50 rounded-xl shadow-sm transition"
                  >
                    {copied ? <Check className="w-4 h-4 text-emerald-600" /> : <Copy className="w-4 h-4" />}
                    {copied ? 'Link Copied!' : 'Copy Menu Link'}
                  </button>
                </div>

                {digitalMenuUrl && (
                  <p className="text-xs text-slate-400 font-mono break-all select-all">
                    {digitalMenuUrl}
                  </p>
                )}
              </div>
            </div>

            {/* Right 1 Col: Live QR Preview */}
            <div className="p-6 flex flex-col items-center justify-center bg-slate-50/50 text-center">
              <div className="p-3 bg-white border border-slate-200 rounded-2xl shadow-sm inline-block mb-3">
                {qrToken ? (
                  <QRCode value={digitalMenuUrl} size={150} />
                ) : (
                  <div className="w-[150px] h-[150px] flex items-center justify-center bg-slate-100 text-slate-400 text-xs">
                    Generating...
                  </div>
                )}
              </div>
              <p className="text-xs font-semibold text-slate-700 uppercase tracking-wider">
                Scan to Browse
              </p>
              <p className="text-[11px] text-slate-400 mt-0.5">Digital Menu QR</p>
            </div>
          </div>
        </Card>

        {/* Section 2: Menu Categories and Fast Availability */}
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div>
              <h2 className="text-lg font-bold text-slate-900">Menu Content & Availability</h2>
              <p className="text-xs text-slate-500">
                Organize your digital menu items and toggle instant stock availability.
              </p>
            </div>

            <div className="flex items-center gap-2">
              <button
                onClick={() => {
                  closeCategoryModal();
                  setShowCategoryModal(true);
                }}
                className="inline-flex items-center gap-1.5 px-3 py-2 text-sm font-medium text-slate-700 bg-white border border-slate-200 rounded-lg hover:bg-slate-50 shadow-sm transition"
              >
                <FolderPlus className="w-4 h-4 text-slate-500" />
                Add Category
              </button>

              <button
                onClick={() => openAddItem()}
                disabled={categories.length === 0}
                className="inline-flex items-center gap-1.5 px-3 py-2 text-sm font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-700 disabled:opacity-50 shadow-sm transition"
              >
                <Plus className="w-4 h-4" />
                Add Item
              </button>
            </div>
          </div>

          {/* Categories & Items Accordion / Cards */}
          {categories.length === 0 ? (
            <Card className="p-12 text-center border-dashed border-2 border-slate-200">
              <Utensils className="w-12 h-12 text-slate-300 mx-auto mb-3" />
              <h3 className="text-base font-bold text-slate-700 mb-1">No Categories Yet</h3>
              <p className="text-xs text-slate-500 max-w-sm mx-auto mb-4">
                Get started by creating your first category (e.g. Starters, Main Course, Drinks).
              </p>
              <button
                onClick={() => setShowCategoryModal(true)}
                className="inline-flex items-center gap-1.5 px-4 py-2 text-sm font-semibold text-white bg-sky-600 rounded-lg hover:bg-sky-700 shadow-sm transition"
              >
                <Plus className="w-4 h-4" />
                Create First Category
              </button>
            </Card>
          ) : (
            <div className="space-y-6">
              {categories.map(category => {
                const categoryItems = items.filter(i => i.menuCategoryId === category.id);

                return (
                  <Card key={category.id} className="border border-slate-200 shadow-sm overflow-hidden">
                    {/* Category Header */}
                    <div className="p-4 bg-slate-50/80 border-b border-slate-200/80 flex items-center justify-between">
                      <div className="flex items-center gap-2.5">
                        <span className="font-bold text-slate-900">{category.name}</span>
                        <Badge variant="slate" className="text-xs bg-white text-slate-600">
                          {categoryItems.length} {categoryItems.length === 1 ? 'item' : 'items'}
                        </Badge>
                        {category.description && (
                          <span className="text-xs text-slate-400 hidden sm:inline truncate max-w-xs">
                            — {category.description}
                          </span>
                        )}
                      </div>

                      <div className="flex items-center gap-1">
                        <button
                          onClick={() => openAddItem(category.id)}
                          title="Add item to this category"
                          className="p-1.5 text-sky-600 hover:bg-sky-50 rounded-lg transition"
                        >
                          <Plus className="w-4 h-4" />
                        </button>
                        <button
                          onClick={() => openEditCategory(category)}
                          title="Edit Category"
                          className="p-1.5 text-slate-500 hover:bg-slate-200/60 rounded-lg transition"
                        >
                          <Edit className="w-4 h-4" />
                        </button>
                        <button
                          onClick={() => handleDeleteCategory(category.id, category.name)}
                          title="Delete Category"
                          className="p-1.5 text-rose-500 hover:bg-rose-50 rounded-lg transition"
                        >
                          <Trash2 className="w-4 h-4" />
                        </button>
                      </div>
                    </div>

                    {/* Category Items */}
                    <div className="divide-y divide-slate-100">
                      {categoryItems.length === 0 ? (
                        <div className="p-6 text-center text-xs text-slate-400">
                          No items in this category yet.{' '}
                          <button
                            onClick={() => openAddItem(category.id)}
                            className="text-sky-600 font-semibold hover:underline"
                          >
                            Add an item
                          </button>
                        </div>
                      ) : (
                        categoryItems.map(item => (
                          <div
                            key={item.id}
                            className={`p-4 flex items-center justify-between gap-4 transition ${
                              !item.isAvailable ? 'bg-slate-50/50' : 'hover:bg-slate-50/30'
                            }`}
                          >
                            <div className="flex items-center gap-3.5 min-w-0">
                              {item.image ? (
                                <img
                                  src={item.image}
                                  alt={item.name}
                                  className="w-12 h-12 rounded-xl object-cover shrink-0 border border-slate-200"
                                />
                              ) : (
                                <div className="w-12 h-12 rounded-xl bg-slate-100 flex items-center justify-center shrink-0 border border-slate-200 text-slate-400">
                                  <Utensils className="w-5 h-5" />
                                </div>
                              )}

                              <div className="min-w-0">
                                <div className="flex items-center gap-2">
                                  <h4 className="font-semibold text-sm text-slate-900 truncate">
                                    {item.name}
                                  </h4>
                                  {!item.isAvailable && (
                                    <Badge className="bg-rose-100 text-rose-700 text-[10px] px-1.5 py-0 border-rose-200">
                                      Sold Out
                                    </Badge>
                                  )}
                                </div>
                                {item.description && (
                                  <p className="text-xs text-slate-400 truncate max-w-md">
                                    {item.description}
                                  </p>
                                )}
                                <div className="text-xs font-bold text-sky-600 mt-0.5">
                                  {currency} {item.price.toFixed(2)}
                                </div>
                              </div>
                            </div>

                            {/* Actions & Instant Availability Switch */}
                            <div className="flex items-center gap-3 shrink-0">
                              <button
                                onClick={() => handleToggleAvailability(item)}
                                className={`px-2.5 py-1 text-xs font-semibold rounded-lg border transition ${
                                  item.isAvailable
                                    ? 'bg-emerald-50 text-emerald-700 border-emerald-200 hover:bg-emerald-100'
                                    : 'bg-slate-100 text-slate-600 border-slate-200 hover:bg-slate-200'
                                }`}
                              >
                                {item.isAvailable ? 'Available' : 'Sold Out'}
                              </button>

                              <button
                                onClick={() => openEditItem(item)}
                                title="Edit Item"
                                className="p-1.5 text-slate-400 hover:text-slate-700 hover:bg-slate-100 rounded-lg transition"
                              >
                                <Edit className="w-4 h-4" />
                              </button>

                              <button
                                onClick={() => handleDeleteItem(item.id, item.name)}
                                title="Delete Item"
                                className="p-1.5 text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-lg transition"
                              >
                                <Trash2 className="w-4 h-4" />
                              </button>
                            </div>
                          </div>
                        ))
                      )}
                    </div>
                  </Card>
                );
              })}
            </div>
          )}
        </div>

        {/* Modal: Category */}
        {showCategoryModal && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 backdrop-blur-xs p-4">
            <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-xl border border-slate-200">
              <div className="flex items-center justify-between mb-4">
                <h3 className="text-lg font-bold text-slate-900">
                  {editingCategoryId ? 'Edit Category' : 'New Category'}
                </h3>
                <button
                  onClick={closeCategoryModal}
                  className="p-1 text-slate-400 hover:text-slate-600 rounded-lg"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>

              <form onSubmit={handleCategorySubmit} className="space-y-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Category Name *
                  </label>
                  <input
                    type="text"
                    required
                    value={categoryName}
                    onChange={e => setCategoryName(e.target.value)}
                    placeholder="e.g. Starters, Main Dishes, Refreshers"
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Description (Optional)
                  </label>
                  <input
                    type="text"
                    value={categoryDesc}
                    onChange={e => setCategoryDesc(e.target.value)}
                    placeholder="Brief description shown to customers"
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Display Order
                  </label>
                  <input
                    type="number"
                    value={categoryOrder}
                    onChange={e => setCategoryOrder(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div className="flex items-center justify-end gap-2 pt-2">
                  <button
                    type="button"
                    onClick={closeCategoryModal}
                    className="px-4 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 rounded-xl transition"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    disabled={saving}
                    className="px-4 py-2 text-sm font-semibold text-white bg-sky-600 hover:bg-sky-700 rounded-xl shadow-sm transition disabled:opacity-50"
                  >
                    {saving ? 'Saving...' : editingCategoryId ? 'Update' : 'Create'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}

        {/* Modal: Item */}
        {showItemModal && (
          <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 backdrop-blur-xs p-4">
            <div className="bg-white rounded-2xl max-w-lg w-full p-6 shadow-xl border border-slate-200 max-h-[90vh] overflow-y-auto">
              <div className="flex items-center justify-between mb-4">
                <h3 className="text-lg font-bold text-slate-900">
                  {editingItemId ? 'Edit Menu Item' : 'New Menu Item'}
                </h3>
                <button
                  onClick={closeItemModal}
                  className="p-1 text-slate-400 hover:text-slate-600 rounded-lg"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>

              <form onSubmit={handleItemSubmit} className="space-y-4">
                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Item Name *
                  </label>
                  <input
                    type="text"
                    required
                    value={itemName}
                    onChange={e => setItemName(e.target.value)}
                    placeholder="e.g. Avocado Toast, Cold Brew"
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div className="grid grid-cols-2 gap-3">
                  <div>
                    <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                      Price ({currency}) *
                    </label>
                    <input
                      type="number"
                      step="0.01"
                      required
                      value={itemPrice}
                      onChange={e => setItemPrice(e.target.value)}
                      placeholder="0.00"
                      className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                    />
                  </div>

                  <div>
                    <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                      Category *
                    </label>
                    <select
                      required
                      value={itemCategoryId}
                      onChange={e => setItemCategoryId(e.target.value)}
                      className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500 bg-white"
                    >
                      <option value="">Select Category</option>
                      {categories.map(c => (
                        <option key={c.id} value={c.id}>
                          {c.name}
                        </option>
                      ))}
                    </select>
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Description
                  </label>
                  <textarea
                    rows={2}
                    value={itemDesc}
                    onChange={e => setItemDesc(e.target.value)}
                    placeholder="Short description of ingredients or preparation"
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Item Image
                  </label>
                  <div className="flex items-center gap-3">
                    {itemImage ? (
                      <img
                        src={itemImage}
                        alt="Current"
                        className="w-14 h-14 rounded-xl object-cover border border-slate-200 shrink-0"
                      />
                    ) : (
                      <div className="w-14 h-14 rounded-xl bg-slate-100 flex items-center justify-center text-slate-400 shrink-0 border border-slate-200">
                        <ImageIcon className="w-6 h-6" />
                      </div>
                    )}
                    <input
                      type="file"
                      accept="image/png,image/jpeg,image/webp"
                      onChange={e => setNewItemImageFile(e.target.files?.[0] || null)}
                      className="text-xs text-slate-500 file:mr-2 file:py-1.5 file:px-3 file:rounded-lg file:border-0 file:text-xs file:font-semibold file:bg-sky-50 file:text-sky-700 hover:file:bg-sky-100"
                    />
                  </div>
                </div>

                <div>
                  <label className="block text-xs font-bold text-slate-700 mb-1 uppercase tracking-wider">
                    Display Order
                  </label>
                  <input
                    type="number"
                    value={itemOrder}
                    onChange={e => setItemOrder(e.target.value)}
                    className="w-full px-3 py-2 text-sm border border-slate-200 rounded-xl focus:outline-none focus:ring-2 focus:ring-sky-500"
                  />
                </div>

                <div className="flex items-center justify-end gap-2 pt-3 border-t border-slate-100">
                  <button
                    type="button"
                    onClick={closeItemModal}
                    className="px-4 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 rounded-xl transition"
                  >
                    Cancel
                  </button>
                  <button
                    type="submit"
                    disabled={saving || uploadingImage}
                    className="px-4 py-2 text-sm font-semibold text-white bg-sky-600 hover:bg-sky-700 rounded-xl shadow-sm transition disabled:opacity-50"
                  >
                    {uploadingImage
                      ? 'Uploading Photo...'
                      : saving
                      ? 'Saving...'
                      : editingItemId
                      ? 'Update Item'
                      : 'Create Item'}
                  </button>
                </div>
              </form>
            </div>
          </div>
        )}

        {/* Hidden Printable Area for window.print() */}
        <div className="hidden print:block fixed inset-0 bg-white p-8 z-50 text-center" ref={printAreaRef}>
          <div className="max-w-md mx-auto border-4 border-slate-900 rounded-3xl p-8 flex flex-col items-center">
            <h1 className="text-3xl font-extrabold text-slate-900 mb-2">
              {restaurantName || 'Welcome'}
            </h1>
            <p className="text-sm font-medium text-slate-600 mb-6 uppercase tracking-wider">
              Scan to view our digital menu
            </p>
            {qrToken && (
              <div className="p-4 bg-white border-2 border-slate-900 rounded-2xl mb-6 inline-block">
                <QRCode value={digitalMenuUrl} size={280} />
              </div>
            )}
            <p className="text-xs text-slate-500">
              Point your smartphone camera to browse menu
            </p>
          </div>
        </div>
      </div>
    </AppShell>
  );
};
