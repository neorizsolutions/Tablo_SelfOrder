import { useAuth } from '../../auth/hooks/useAuth';
import React, { useState, useEffect } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { MenuCategory, MenuItem } from '../../../services/api/adminApi';
import {
  Utensils,
  Plus,
  Trash2,
  FolderPlus,
  RefreshCw,
  X,
  Sparkles,
  Edit,
  ListPlus,
  Image as ImageIcon,
  Upload
} from 'lucide-react';

export const MenuManagementPage: React.FC = () => {
  const [categories, setCategories] = useState<MenuCategory[]>([]);
  const { user } = useAuth();
  const [changingAvailability, setChangingAvailability] = useState<string[]>([]);

  const changeAvailability = async (item: MenuItem) => {
    setChangingAvailability(previous => [...previous, item.id]);
    setError(null);
    try {
      const result = await adminApi.setItemAvailability(item.id, !item.isAvailable);
      if (!result.succeeded || !result.data) {
        setError(result.message || 'Could not update item availability.');
        return;
      }
      const availability = result.data.isAvailable;
      setItems(previous => previous.map(row => row.id === item.id ? { ...row, isAvailable: availability } : row));
    } catch {
      setError('Could not update item availability.');
    } finally {
      setChangingAvailability(previous => previous.filter(id => id !== item.id));
    }
  };

  const [items, setItems] = useState<MenuItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  // Modals & form state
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

  const [stockTrackingEnabled, setStockTrackingEnabled] = useState(false);
  const [stockQuantity, setStockQuantity] = useState('');
  const [lowStockThreshold, setLowStockThreshold] = useState('');
  // Preserve the item's active/available state on edit so updates don't reset them
  const [editItemIsAvailable, setEditItemIsAvailable] = useState(true);
  const [editItemIsActive, setEditItemIsActive] = useState(true);

  const [showModifiersModal, setShowModifiersModal] = useState(false);
  const [selectedMenuItem, setSelectedMenuItem] = useState<MenuItem | null>(null);
  const [modifierName, setModifierName] = useState('');
  const [modifierPrice, setModifierPrice] = useState('');

  const [saving, setSaving] = useState(false);

  const loadData = React.useCallback(async () => {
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
    } catch (err) { console.error(err);

      setError('Failed to load menu database.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadData();
  }, [loadData]);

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

  const handleAddCategorySubmit = async (e: React.FormEvent) => {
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
          alert(res.message ?? 'Failed to update category.');
        }
      } else {
        const res = await adminApi.createCategory({
          name: categoryName.trim(),
          description: categoryDesc.trim() || undefined,
          displayOrder: parseInt(categoryOrder) || 1,
        });
        if (res.succeeded && res.data) {
          setCategories(prev => [...prev, res.data!].sort((a, b) => a.displayOrder - b.displayOrder));
          closeCategoryModal();
        } else {
          alert(res.message ?? 'Failed to create category.');
        }
      }
    } catch (err) { console.error(err);

      alert('Error saving category.');
    } finally {
      setSaving(false);
    }
  };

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
    setStockTrackingEnabled(false);
    setStockQuantity('');
    setLowStockThreshold('');
    setEditItemIsAvailable(true);
    setEditItemIsActive(true);
    setUploadingImage(false);
  };

  const openEditItem = (item: MenuItem) => {
    setEditingItemId(item.id);
    setItemCategoryId(item.menuCategoryId);
    setItemName(item.name);
    setItemDesc(item.description || '');
    setItemPrice(item.price.toString());
    setItemOrder(item.displayOrder.toString());
    setItemImage(item.image || null);
    setStockTrackingEnabled(item.stockTrackingEnabled || false);
    setStockQuantity(item.stockQuantity !== null ? item.stockQuantity.toString() : '');
    setLowStockThreshold(item.lowStockThreshold !== null ? item.lowStockThreshold.toString() : '');
    // Preserve existing availability/active state so edit doesn't reset them
    setEditItemIsAvailable(item.isAvailable ?? true);
    setEditItemIsActive(item.isActive ?? true);
    setShowItemModal(true);
  };

  const handleAddItemSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!itemName.trim() || !itemPrice || !itemCategoryId || saving) return;
    setSaving(true);
    try {
      if (editingItemId) {
        const res = await adminApi.updateItem(editingItemId, {
          menuCategoryId: itemCategoryId,
          name: itemName.trim(),
          description: itemDesc.trim() || undefined,
          price: parseFloat(itemPrice) || 0,
          isAvailable: editItemIsAvailable,
          isActive: editItemIsActive,
          displayOrder: parseInt(itemOrder) || 1,
          stockTrackingEnabled,
          stockQuantity: stockQuantity ? parseInt(stockQuantity) : null,
          lowStockThreshold: lowStockThreshold ? parseInt(lowStockThreshold) : null,
        });
        if (res.succeeded && res.data) {
          setItems(prev => prev.map(i => i.id === editingItemId ? res.data! : i).sort((a, b) => a.displayOrder - b.displayOrder));
          closeItemModal();
        } else {
          let errorMsg = res.message ?? 'Failed to update item.';
          if (res.errors) {
            errorMsg += '\n\n' + Object.entries(res.errors).map(([field, msgs]) => `${field}: ${msgs.join(', ')}`).join('\n');
          }
          alert(errorMsg);
        }
      } else {
        const res = await adminApi.createItem({
          menuCategoryId: itemCategoryId,
          name: itemName.trim(),
          description: itemDesc.trim() || undefined,
          price: parseFloat(itemPrice) || 0,
          isAvailable: true,
          displayOrder: parseInt(itemOrder) || 1,
          stockTrackingEnabled,
          stockQuantity: stockQuantity ? parseInt(stockQuantity) : null,
          lowStockThreshold: lowStockThreshold ? parseInt(lowStockThreshold) : null,
        });
        if (res.succeeded && res.data) {
          const newItem = res.data;
          setItems(prev => [...prev, newItem].sort((a, b) => a.displayOrder - b.displayOrder));
          
          if (newItemImageFile) {
             try {
                setUploadingImage(true);
                const uploadRes = await adminApi.uploadItemImage(newItem.id, newItemImageFile);
                if (uploadRes.succeeded && uploadRes.data) {
                   setItems(prev => prev.map(i => i.id === newItem.id ? uploadRes.data! : i));
                } else {
                   alert(uploadRes.message ?? 'Item created, but failed to upload image.');
                }
             } catch (err) { console.error(err);

                alert('Item created, but error uploading image.');
             } finally {
                setUploadingImage(false);
             }
          }
          closeItemModal();
        } else {
          let errorMsg = res.message ?? 'Failed to create item.';
          if (res.errors) {
            errorMsg += '\n\n' + Object.entries(res.errors).map(([field, msgs]) => `${field}: ${msgs.join(', ')}`).join('\n');
          }
          alert(errorMsg);
        }
      }
    } catch (err) { console.error(err);

      alert('Error saving item.');
    } finally {
      setSaving(false);
    }
  };

  const handleUploadImage = async (e: React.ChangeEvent<HTMLInputElement>) => {
    if (!e.target.files || e.target.files.length === 0 || !editingItemId) return;
    const file = e.target.files[0];
    
    // Size validation
    if (file.size > 5 * 1024 * 1024) {
      alert("Image size must be less than 5MB.");
      return;
    }
    
    // Type validation
    if (!['image/jpeg', 'image/png', 'image/webp'].includes(file.type)) {
      alert("Unsupported image format. Use JPEG, PNG, or WebP.");
      return;
    }

    setUploadingImage(true);
    try {
      const res = await adminApi.uploadItemImage(editingItemId, file);
      if (res.succeeded && res.data) {
        const updatedItem = res.data;
        setItems(prev => prev.map(i => i.id === editingItemId ? updatedItem : i));
        setItemImage(updatedItem.image || null);
      } else {
        alert(res.message ?? 'Failed to upload image.');
      }
    } catch (err) { console.error(err);

      alert('Error uploading image.');
    } finally {
      setUploadingImage(false);
      // Reset input
      e.target.value = '';
    }
  };

  const handleRemoveImage = async () => {
    if (!editingItemId || !window.confirm("Remove food image?")) return;
    
    setUploadingImage(true);
    try {
      const res = await adminApi.deleteItemImage(editingItemId);
      if (res.succeeded && res.data) {
        const updatedItem = res.data;
        setItems(prev => prev.map(i => i.id === editingItemId ? updatedItem : i));
        setItemImage(null);
      } else {
        alert(res.message ?? 'Failed to remove image.');
      }
    } catch (err) { console.error(err);

      alert('Error removing image.');
    } finally {
      setUploadingImage(false);
    }
  };

  const handleDeleteCategory = async (id: string) => {
    if (!window.confirm('Delete this category? Items in this category might be affected.')) return;
    try {
      const res = await adminApi.deleteCategory(id);
      if (res.succeeded) {
        setCategories(prev => prev.filter(c => c.id !== id));
      } else {
        alert(res.message ?? 'Failed to delete category.');
      }
    } catch (err) { console.error(err);

    }
  };

  const handleDeleteItem = async (id: string) => {
    if (!window.confirm('Delete this menu item?')) return;
    try {
      const res = await adminApi.deleteItem(id);
      if (res.succeeded) {
        setItems(prev => prev.filter(i => i.id !== id));
        loadData(); // Sync with backend state
      } else {
        alert(res.message ?? 'Failed to delete item.');
      }
    } catch (err) { console.error(err);

    }
  };

  const openModifiersModal = (item: MenuItem) => {
    setSelectedMenuItem(item);
    setShowModifiersModal(true);
  };

  const handleAddModifier = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedMenuItem || !modifierName.trim() || !modifierPrice || saving) return;
    setSaving(true);
    try {
      const res = await adminApi.addModifier(selectedMenuItem.id, {
        name: modifierName.trim(),
        price: parseFloat(modifierPrice) || 0,
        isActive: true
      });
      if (res.succeeded && res.data) {
        const addedModifier = res.data;
        setItems(prev => prev.map(i => {
          if (i.id === selectedMenuItem.id) {
            return { ...i, modifiers: [...(i.modifiers || []), addedModifier] };
          }
          return i;
        }));
        setSelectedMenuItem(prev => prev ? { ...prev, modifiers: [...(prev.modifiers || []), addedModifier] } : null);
        setModifierName('');
        setModifierPrice('');
      } else {
        alert(res.message ?? 'Failed to add modifier.');
      }
    } catch (err) { console.error(err);

      alert('Error adding modifier.');
    } finally {
      setSaving(false);
    }
  };

  const handleDeleteModifier = async (modifierId: string) => {
    if (!selectedMenuItem || !window.confirm('Delete this modifier?')) return;
    try {
      const res = await adminApi.deleteModifier(selectedMenuItem.id, modifierId);
      if (res.succeeded) {
        setItems(prev => prev.map(i => {
          if (i.id === selectedMenuItem.id) {
            return { ...i, modifiers: (i.modifiers || []).filter(m => m.id !== modifierId) };
          }
          return i;
        }));
        setSelectedMenuItem(prev => prev ? { ...prev, modifiers: (prev.modifiers || []).filter(m => m.id !== modifierId) } : null);
      } else {
        alert(res.message ?? 'Failed to delete modifier.');
      }
    } catch (err) { console.error(err);

    }
  };

  return (
    <AppShell title="Menu Editor">
      <div className="space-y-6">
        {/* Controls Block */}
        <div className="bg-gray-50 p-4 border border-gray-200 rounded-2xl flex flex-col sm:flex-row items-center justify-between gap-4 select-none">
          <div>
            <h2 className="text-sm font-bold text-gray-900">Menu & Catalog Manager</h2>
            <p className="text-xs text-gray-500 mt-0.5">Organize categories, create food items, and edit pricing structures.</p>
          </div>
          <div className="flex items-center gap-3 w-full sm:w-auto">
            <button
              onClick={() => { closeCategoryModal(); setShowCategoryModal(true); }}
              className="px-3.5 py-1.5 bg-gray-100 hover:bg-gray-200 text-gray-900 border border-gray-300 text-xs font-bold rounded-xl flex items-center gap-1.5 cursor-pointer"
            >
              <FolderPlus className="w-4 h-4" /> Add Category
            </button>
            <button
              onClick={() => { closeItemModal(); setShowItemModal(true); }}
              className="px-3.5 py-1.5 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-700 hover:to-green-800 text-white text-xs font-black rounded-xl flex items-center gap-1.5 cursor-pointer shadow-lg shadow-green-500/10"
            >
              <Plus className="w-4 h-4" /> Add Food Item
            </button>
          </div>
        </div>

        {error && (
          <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-4 rounded-xl text-sm">
            {error}
          </div>
        )}

        {loading ? (
          <div className="text-center py-12 text-gray-400 text-sm">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-green-600" />
            Loading menu records...
          </div>
        ) : categories.length === 0 ? (
          <div className="text-center py-16 bg-gray-50 border border-slate-900 rounded-2xl text-gray-400">
            <Utensils className="w-10 h-10 mx-auto mb-2.5 text-slate-650" />
            <p className="font-semibold text-sm">Menu is empty. Start by adding a category first.</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            {/* Categories List Side Pane */}
            <div className="space-y-4">
              <div className="border-b border-gray-200 pb-2">
                <h3 className="text-xs font-bold text-gray-500 uppercase tracking-wider">Categories</h3>
              </div>
              <div className="space-y-2.5">
                {categories.map(c => (
                  <div key={c.id} className="flex justify-between items-center p-3 bg-gray-50 rounded-xl border border-gray-200">
                    <div>
                      <p className="text-sm font-semibold text-gray-900">{c.name}</p>
                      <p className="text-[10px] text-gray-400">Order: {c.displayOrder}</p>
                    </div>
                    <div className="flex items-center gap-1">
                      <button
                        onClick={() => openEditCategory(c)}
                        className="p-1.5 text-gray-400 hover:text-green-600 hover:bg-green-50 rounded-lg transition-colors cursor-pointer"
                      >
                        <Edit className="w-3.5 h-3.5" />
                      </button>
                      <button
                        onClick={() => handleDeleteCategory(c.id)}
                        className="p-1.5 text-gray-400 hover:text-rose-400 hover:bg-rose-500/10 rounded-lg transition-colors cursor-pointer"
                      >
                        <Trash2 className="w-3.5 h-3.5" />
                      </button>
                    </div>
                  </div>
                ))}
              </div>
            </div>

            {/* Menu Items List Pane */}
            <div className="lg:col-span-2 space-y-6">
              <div className="border-b border-gray-200 pb-2">
                <h3 className="text-xs font-bold text-gray-500 uppercase tracking-wider">Catalog Items</h3>
              </div>

              {categories.map(category => {
                const catItems = items.filter(i => i.menuCategoryId === category.id);
                return (
                  <div key={category.id} className="space-y-3">
                    <h4 className="text-xs font-black text-green-600 uppercase tracking-wider block">{category.name}</h4>
                    {catItems.length === 0 ? (
                      <p className="text-xs text-gray-400 italic pl-1 pb-2">No food items added in this category.</p>
                    ) : (
                      <div className="space-y-2.5 pb-2">
                        {catItems.map(item => (
                          <div key={item.id} className="flex flex-col p-3.5 bg-gray-50 rounded-xl border border-gray-200 text-sm">
                            <div className="flex justify-between items-start">
                              <div className="flex items-center gap-3">
                                {item.image ? (
                                  <img src={item.image} alt={item.name} className="w-12 h-12 rounded-lg object-cover bg-gray-100" />
                                ) : (
                                  <div className="w-12 h-12 rounded-lg bg-gray-100 flex items-center justify-center border border-gray-300">
                                    <Utensils className="w-5 h-5 text-slate-600" />
                                  </div>
                                )}
                                <div>
                                  <div className="flex items-center gap-2">
                                    <span className="font-semibold text-gray-900">{item.name}</span>
                                    {!item.isAvailable && (
                                      <Badge variant="rose" size="sm">Out of Stock</Badge>
                                    )}
                                    {(item.modifiers?.length || 0) > 0 && (
                                      <Badge variant="amber" size="sm">{item.modifiers.length} Modifiers</Badge>
                                    )}
                                  </div>
                                  {item.description && (
                                    <p className="text-xs text-gray-500 mt-0.5 line-clamp-1">{item.description}</p>
                                  )}
                                </div>
                              </div>
                              <div className="flex items-center gap-2">
                                {user?.permissions?.includes('menu.update') && (
                                  <button type="button" role="switch" aria-label={item.name + ' availability'}
                                    aria-checked={item.isAvailable} disabled={changingAvailability.includes(item.id)}
                                    onClick={() => changeAvailability(item)}
                                    className="rounded-lg border px-2 py-1 font-medium disabled:opacity-50">
                                    {item.isAvailable ? 'Available' : 'Off'}
                                  </button>
                                )}
                                <span className="font-bold text-gray-900 mr-2">₹{item.price.toFixed(2)}</span>
                                <button
                                  title="Edit Item"
                                  onClick={() => openEditItem(item)}
                                  className="p-1.5 text-gray-400 hover:text-green-600 hover:bg-green-50 rounded-lg transition-colors cursor-pointer"
                                >
                                  <Edit className="w-3.5 h-3.5" />
                                </button>
                                <button
                                  title="Manage Modifiers"
                                  onClick={() => openModifiersModal(item)}
                                  className="p-1.5 text-gray-400 hover:text-blue-400 hover:bg-blue-500/10 rounded-lg transition-colors cursor-pointer"
                                >
                                  <ListPlus className="w-3.5 h-3.5" />
                                </button>
                                <button
                                  title="Delete Item"
                                  onClick={() => handleDeleteItem(item.id)}
                                  className="p-1.5 text-gray-400 hover:text-rose-400 hover:bg-rose-500/10 rounded-lg transition-colors cursor-pointer"
                                >
                                  <Trash2 className="w-3.5 h-3.5" />
                                </button>
                              </div>
                            </div>
                            
                            {/* Inline Modifiers preview (optional) */}
                            {(item.modifiers?.length || 0) > 0 && (
                              <div className="mt-2 pt-2 border-t border-gray-100 flex flex-wrap gap-1.5">
                                {item.modifiers.map(mod => (
                                  <span key={mod.id} className="text-[9px] bg-gray-100 text-gray-700 px-1.5 py-0.5 rounded uppercase font-semibold">
                                    {mod.name} (+₹{mod.price.toFixed(2)})
                                  </span>
                                ))}
                              </div>
                            )}
                          </div>
                        ))}
                      </div>
                    )}
                  </div>
                );
              })}
            </div>
          </div>
        )}

        {/* Modal: Category */}
        {showCategoryModal && (
          <div className="fixed inset-0 bg-gray-50/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-white border border-gray-200 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl">
              <button
                onClick={closeCategoryModal}
                className="absolute top-4 right-4 text-gray-500 hover:text-gray-900 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
              <form onSubmit={handleAddCategorySubmit} className="p-6 space-y-4">
                <h3 className="text-base font-bold text-gray-900 flex items-center gap-2">
                  <FolderPlus className="w-5 h-5 text-green-600" /> {editingCategoryId ? 'Edit Menu Category' : 'Create Menu Category'}
                </h3>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Category Name</label>
                  <input
                    type="text"
                    required
                    value={categoryName}
                    onChange={e => setCategoryName(e.target.value)}
                    placeholder="e.g. Desserts, Beverages"
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Description (Optional)</label>
                  <input
                    type="text"
                    value={categoryDesc}
                    onChange={e => setCategoryDesc(e.target.value)}
                    placeholder="e.g. Sweet treats and cakes"
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Sort Order</label>
                  <input
                    type="number"
                    value={categoryOrder}
                    onChange={e => setCategoryOrder(e.target.value)}
                    placeholder="1"
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  />
                </div>
                <button
                  type="submit"
                  disabled={saving}
                  className="w-full py-2.5 bg-gradient-to-r from-green-600 to-green-700 text-white font-bold rounded-xl text-sm transition-all cursor-pointer"
                >
                  {saving ? 'Saving...' : (editingCategoryId ? 'Update Category' : 'Create Category')}
                </button>
              </form>
            </div>
          </div>
        )}

        {/* Modal: Item */}
        {showItemModal && (
          <div className="fixed inset-0 bg-gray-50/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-white border border-gray-200 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl">
              <button
                onClick={closeItemModal}
                className="absolute top-4 right-4 text-gray-500 hover:text-gray-900 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
              <form onSubmit={handleAddItemSubmit} className="p-6 space-y-4">
                <h3 className="text-base font-bold text-gray-900 flex items-center gap-2">
                  <Sparkles className="w-5 h-5 text-green-600" /> {editingItemId ? 'Edit Menu Item' : 'Create Menu Item'}
                </h3>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Category</label>
                  <select
                    required
                    value={itemCategoryId}
                    onChange={e => setItemCategoryId(e.target.value)}
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  >
                    <option value="">Select Category</option>
                    {categories.map(c => (
                      <option key={c.id} value={c.id}>{c.name}</option>
                    ))}
                  </select>
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Item Name</label>
                  <input
                    type="text"
                    required
                    value={itemName}
                    onChange={e => setItemName(e.target.value)}
                    placeholder="e.g. Vanilla Milkshake"
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-[10px] uppercase font-bold text-gray-400">Description (Optional)</label>
                  <input
                    type="text"
                    value={itemDesc}
                    onChange={e => setItemDesc(e.target.value)}
                    placeholder="e.g. Creamy vanilla bean scoop blended with fresh milk"
                    className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                  />
                </div>
                <div className="grid grid-cols-2 gap-4">
                  <div className="space-y-1">
                    <label className="text-[10px] uppercase font-bold text-gray-400">Price (INR)</label>
                    <input
                      type="number"
                      step="0.01"
                      required
                      value={itemPrice}
                      onChange={e => setItemPrice(e.target.value)}
                      placeholder="250.00"
                      className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                    />
                  </div>
                  <div className="space-y-1">
                    <label className="text-[10px] uppercase font-bold text-gray-400">Sort Order</label>
                    <input
                      type="number"
                      value={itemOrder}
                      onChange={e => setItemOrder(e.target.value)}
                      placeholder="1"
                      className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                    />
                  </div>
                </div>

                {/* Inventory & Stock Section */}
                <div className="space-y-4 pt-2 border-t border-gray-100">
                  <div className="flex items-center justify-between bg-white/50 p-3 rounded-xl border border-gray-200">
                    <div>
                      <label className="text-xs font-bold text-gray-900">Track Stock / Inventory</label>
                      <p className="text-[10px] text-gray-500 mt-0.5">Automatically mark as sold out when stock runs out.</p>
                    </div>
                    <label className="relative inline-flex items-center cursor-pointer">
                      <input
                        type="checkbox"
                        className="sr-only peer"
                        checked={stockTrackingEnabled}
                        onChange={e => setStockTrackingEnabled(e.target.checked)}
                      />
                      <div className="w-9 h-5 bg-gray-200 peer-focus:outline-none rounded-full peer peer-checked:after:translate-x-full peer-checked:after:border-white after:content-[''] after:absolute after:top-[2px] after:left-[2px] after:bg-white after:border-gray-300 after:border after:rounded-full after:h-4 after:w-4 after:transition-all peer-checked:bg-green-600"></div>
                    </label>
                  </div>

                  {stockTrackingEnabled && (
                    <div className="grid grid-cols-2 gap-4">
                      <div className="space-y-1">
                        <label className="text-[10px] uppercase font-bold text-gray-400">Current Stock Quantity</label>
                        <input
                          type="number"
                          value={stockQuantity}
                          onChange={e => setStockQuantity(e.target.value)}
                          placeholder="e.g. 50"
                          className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                        />
                      </div>
                      <div className="space-y-1">
                        <label className="text-[10px] uppercase font-bold text-gray-400">Low Stock Alert at</label>
                        <input
                          type="number"
                          value={lowStockThreshold}
                          onChange={e => setLowStockThreshold(e.target.value)}
                          placeholder="e.g. 10"
                          className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                        />
                      </div>
                    </div>
                  )}
                </div>

                {/* Image Section inside Edit Modal */}
                {editingItemId && (
                  <div className="space-y-2 pt-2 border-t border-gray-100">
                    <label className="text-[10px] uppercase font-bold text-gray-400">Food Image</label>
                    <div className="bg-gray-50/50 p-4 rounded-xl border border-gray-200 flex items-center justify-between">
                      {itemImage ? (
                        <div className="flex items-center gap-4">
                          <img src={itemImage} alt="Preview" className="w-16 h-16 rounded-lg object-cover bg-gray-100 border border-gray-300" />
                          <div className="flex flex-col gap-1">
                            <label className={`cursor-pointer text-xs font-bold ${uploadingImage ? 'text-gray-400' : 'text-blue-400 hover:text-blue-300'}`}>
                              {uploadingImage ? 'Uploading...' : 'Replace Image'}
                              <input type="file" className="hidden" accept=".jpg,.jpeg,.png,.webp" onChange={handleUploadImage} disabled={uploadingImage} />
                            </label>
                            <button type="button" onClick={handleRemoveImage} disabled={uploadingImage} className="text-xs font-bold text-rose-500 hover:text-rose-400 text-left">
                              Remove
                            </button>
                          </div>
                        </div>
                      ) : (
                        <div className="flex items-center gap-4">
                          <div className="w-16 h-16 rounded-lg bg-gray-100 flex items-center justify-center border border-gray-300 border-dashed">
                            <ImageIcon className="w-6 h-6 text-slate-600" />
                          </div>
                          <div>
                            <label className={`cursor-pointer px-3 py-1.5 ${uploadingImage ? 'bg-gray-100 text-gray-400 cursor-not-allowed' : 'bg-gray-100 hover:bg-gray-200 text-gray-900'} text-xs font-bold rounded-lg border border-gray-300 transition-colors inline-flex items-center gap-1.5`}>
                              {uploadingImage ? 'Uploading...' : <><Upload className="w-3.5 h-3.5" /> Add Food Image</>}
                              <input type="file" className="hidden" accept=".jpg,.jpeg,.png,.webp" onChange={handleUploadImage} disabled={uploadingImage} />
                            </label>
                          </div>
                        </div>
                      )}
                    </div>
                  </div>
                )}
                {!editingItemId && (
                  <div className="space-y-2 pt-2 border-t border-gray-100">
                    <label className="text-[10px] uppercase font-bold text-gray-400">Food Image</label>
                    <p className="text-[10px] text-gray-400 mb-2 leading-tight">Image will be uploaded automatically after the item is created.</p>
                    <div className="bg-gray-50/50 p-4 rounded-xl border border-gray-200 flex items-center justify-between">
                      {newItemImageFile ? (
                        <div className="flex items-center gap-4">
                          <img src={URL.createObjectURL(newItemImageFile)} alt="Preview" className="w-16 h-16 rounded-lg object-cover bg-gray-100 border border-gray-300" />
                          <div className="flex flex-col gap-1">
                            <label className="cursor-pointer text-xs font-bold text-blue-400 hover:text-blue-300">
                              Change Image
                              <input type="file" className="hidden" accept=".jpg,.jpeg,.png,.webp" onChange={(e) => {
                                if (e.target.files && e.target.files.length > 0) {
                                  if (e.target.files[0].size > 5 * 1024 * 1024) { alert("Max 5MB"); return; }
                                  setNewItemImageFile(e.target.files[0]);
                                }
                              }} />
                            </label>
                            <button type="button" onClick={() => setNewItemImageFile(null)} className="text-xs font-bold text-rose-500 hover:text-rose-400 text-left">
                              Remove
                            </button>
                          </div>
                        </div>
                      ) : (
                        <div className="flex items-center gap-4">
                          <div className="w-16 h-16 rounded-lg bg-gray-100 flex items-center justify-center border border-gray-300 border-dashed">
                            <ImageIcon className="w-6 h-6 text-slate-600" />
                          </div>
                          <div>
                            <label className="cursor-pointer px-3 py-1.5 bg-gray-100 hover:bg-gray-200 text-gray-900 text-xs font-bold rounded-lg border border-gray-300 transition-colors inline-flex items-center gap-1.5">
                              <Upload className="w-3.5 h-3.5" /> Select Image
                              <input type="file" className="hidden" accept=".jpg,.jpeg,.png,.webp" onChange={(e) => {
                                if (e.target.files && e.target.files.length > 0) {
                                  if (e.target.files[0].size > 5 * 1024 * 1024) { alert("Max 5MB"); return; }
                                  setNewItemImageFile(e.target.files[0]);
                                }
                              }} />
                            </label>
                          </div>
                        </div>
                      )}
                    </div>
                  </div>
                )}

                <button
                  type="submit"
                  disabled={saving || uploadingImage}
                  className="w-full py-2.5 bg-gradient-to-r from-green-600 to-green-700 text-white font-bold rounded-xl text-sm transition-all cursor-pointer disabled:opacity-70"
                >
                  {saving ? (uploadingImage ? 'Uploading Image...' : 'Saving...') : (editingItemId ? 'Update Item' : 'Create Item')}
                </button>
              </form>
            </div>
          </div>
        )}

        {/* Modal: Modifiers */}
        {showModifiersModal && selectedMenuItem && (
          <div className="fixed inset-0 bg-gray-50/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
            <div className="bg-white border border-gray-200 rounded-2xl w-full max-w-md overflow-hidden relative shadow-2xl flex flex-col max-h-[85vh]">
              <div className="p-4 border-b border-gray-200 flex justify-between items-center bg-white/50">
                <h3 className="text-base font-bold text-gray-900 flex items-center gap-2">
                  <ListPlus className="w-5 h-5 text-green-600" /> Modifiers for {selectedMenuItem.name}
                </h3>
                <button
                  onClick={() => setShowModifiersModal(false)}
                  className="text-gray-500 hover:text-gray-900 cursor-pointer"
                >
                  <X className="w-5 h-5" />
                </button>
              </div>
              
              <div className="p-6 overflow-y-auto space-y-6">
                {/* Existing Modifiers */}
                <div className="space-y-2">
                  <h4 className="text-[10px] uppercase font-bold text-gray-400">Current Modifiers</h4>
                  {(!selectedMenuItem.modifiers || selectedMenuItem.modifiers.length === 0) ? (
                    <p className="text-xs text-gray-400 italic py-2">No modifiers added yet.</p>
                  ) : (
                    <div className="space-y-2">
                      {selectedMenuItem.modifiers.map(mod => (
                        <div key={mod.id} className="flex justify-between items-center p-2.5 bg-gray-50 rounded-xl border border-gray-200">
                          <div>
                            <span className="text-sm font-semibold text-gray-900 block">{mod.name}</span>
                            <span className="text-xs font-bold text-gray-500">+₹{mod.price.toFixed(2)}</span>
                          </div>
                          <button
                            onClick={() => handleDeleteModifier(mod.id)}
                            className="p-1.5 text-gray-400 hover:text-rose-400 hover:bg-rose-500/10 rounded-lg transition-colors cursor-pointer"
                          >
                            <Trash2 className="w-4 h-4" />
                          </button>
                        </div>
                      ))}
                    </div>
                  )}
                </div>

                {/* Add New Modifier Form */}
                <form onSubmit={handleAddModifier} className="bg-gray-50 p-4 rounded-xl border border-gray-200 space-y-3">
                  <h4 className="text-xs font-bold text-gray-700">Add New Modifier</h4>
                  <div className="grid grid-cols-3 gap-2">
                    <div className="col-span-2">
                      <input
                        type="text"
                        required
                        value={modifierName}
                        onChange={e => setModifierName(e.target.value)}
                        placeholder="e.g. Extra Cheese"
                        className="w-full p-2 bg-white text-gray-900 text-xs border border-gray-200 rounded-lg focus:outline-none focus:border-green-600"
                      />
                    </div>
                    <div className="col-span-1">
                      <input
                        type="number"
                        step="0.01"
                        required
                        value={modifierPrice}
                        onChange={e => setModifierPrice(e.target.value)}
                        placeholder="Price (0.00)"
                        className="w-full p-2 bg-white text-gray-900 text-xs border border-gray-200 rounded-lg focus:outline-none focus:border-green-600"
                      />
                    </div>
                  </div>
                  <button
                    type="submit"
                    disabled={saving}
                    className="w-full py-2 bg-gray-100 hover:bg-gray-200 text-gray-900 border border-gray-300 text-xs font-bold rounded-lg transition-all cursor-pointer"
                  >
                    {saving ? 'Adding...' : 'Add Modifier'}
                  </button>
                </form>
              </div>
            </div>
          </div>
        )}

      </div>
    </AppShell>
  );
};
