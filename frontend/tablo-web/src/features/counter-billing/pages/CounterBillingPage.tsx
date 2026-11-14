import React, { useState, useEffect, useMemo, useRef, useCallback } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import {
  Search,
  Plus,
  Minus,
  Trash2,
  Printer,
  RotateCcw,
  Banknote,
  CheckCircle2,
  AlertCircle,
  X,
  History,
  ShoppingBag,
} from 'lucide-react';
import {
  counterBillingApi,
  type CounterMenuResponse,
  type CounterItemDto,
  type CounterModifierDto,
  type CounterBillResponse,
} from '../../../services/api/counterBillingApi';

interface CartLineItem {
  id: string; // unique cart entry id
  menuItemId: string;
  name: string;
  basePrice: number;
  quantity: number;
  selectedModifiers: CounterModifierDto[];
  totalPrice: number;
}

export const CounterBillingPage: React.FC = () => {
  const [menu, setMenu] = useState<CounterMenuResponse | null>(null);
  const [loading, setLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  // Search & Filter
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [selectedCategoryId, setSelectedCategoryId] = useState<string>('ALL');
  const searchInputRef = useRef<HTMLInputElement>(null);

  // Cart State
  const [cartItems, setCartItems] = useState<CartLineItem[]>([]);
  const [fulfillmentType, setFulfillmentType] = useState<0 | 1>(0);
  const [customerName, setCustomerName] = useState<string>('');
  const [customerPhone, setCustomerPhone] = useState<string>('');

  // Modifier selection modal state
  const [itemForModifiers, setItemForModifiers] = useState<CounterItemDto | null>(null);
  const [selectedModIds, setSelectedModIds] = useState<string[]>([]);

  // Cash Collection Modal
  const [isCashModalOpen, setIsCashModalOpen] = useState<boolean>(false);
  const [amountTenderedStr, setAmountTenderedStr] = useState<string>('');
  const [isSubmitting, setIsSubmitting] = useState<boolean>(false);
  const [submitError, setSubmitError] = useState<string | null>(null);

  // Completed Bill / Receipt View
  const [completedBill, setCompletedBill] = useState<CounterBillResponse | null>(null);

  // Past Bill Lookup Modal
  const [isLookupModalOpen, setIsLookupModalOpen] = useState<boolean>(false);
  const [lookupOrderNumber, setLookupOrderNumber] = useState<string>('');
  const [lookupLoading, setLookupLoading] = useState<boolean>(false);
  const [lookupError, setLookupError] = useState<string | null>(null);

  // Current Idempotency Key (fresh per bill session)
  const [idempotencyKey, setIdempotencyKey] = useState<string>(() => generateIdempotencyKey());

  function generateIdempotencyKey(): string {
    return 'cb-' + Date.now().toString(36) + '-' + Math.random().toString(36).substring(2, 9);
  }

  // Load menu data
  const loadMenu = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await counterBillingApi.getMenu();
      if (res.succeeded && res.data) {
        setMenu(res.data);
      } else {
        setError(res.message || 'Unable to load menu. Please check your network connection.');
      }
    } catch {
      setError('Unable to load menu items. Please try again.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadMenu();
  }, [loadMenu]);

  // Keyboard shortcuts: '/' focuses search, 'F2' starts new bill, 'Escape' closes modals
  useEffect(() => {
    const handleKeyDown = (e: KeyboardEvent) => {
      if (e.key === '/' && document.activeElement?.tagName !== 'INPUT' && document.activeElement?.tagName !== 'TEXTAREA') {
        e.preventDefault();
        searchInputRef.current?.focus();
      } else if (e.key === 'F2') {
        e.preventDefault();
        handleNewBill();
      } else if (e.key === 'Escape') {
        if (itemForModifiers) setItemForModifiers(null);
        else if (isCashModalOpen) setIsCashModalOpen(false);
        else if (isLookupModalOpen) setIsLookupModalOpen(false);
      }
    };
    window.addEventListener('keydown', handleKeyDown);
    return () => window.removeEventListener('keydown', handleKeyDown);
  }, [itemForModifiers, isCashModalOpen, isLookupModalOpen]);

  // Flattened items for search and category filtering
  const filteredItems = useMemo(() => {
    if (!menu) return [];
    let items: CounterItemDto[] = [];
    if (selectedCategoryId === 'ALL') {
      items = menu.categories.flatMap(c => c.items);
    } else {
      const cat = menu.categories.find(c => c.id === selectedCategoryId);
      items = cat ? cat.items : [];
    }

    if (searchQuery.trim()) {
      const q = searchQuery.toLowerCase().trim();
      items = items.filter(
        i => i.name.toLowerCase().includes(q) || (i.description && i.description.toLowerCase().includes(q))
      );
    }

    return items;
  }, [menu, selectedCategoryId, searchQuery]);

  // Cart Calculations
  const { subtotal, taxAmount, serviceChargeAmount, grandTotal } = useMemo(() => {
    const sub = cartItems.reduce((acc, item) => acc + item.totalPrice, 0);
    const taxRate = menu?.taxEnabled ? menu.taxRate : 0;
    const tax = Math.round(sub * (taxRate / 100) * 100) / 100;
    const scRate = menu?.serviceChargeEnabled ? menu.serviceChargeRate : 0;
    const sc = Math.round(sub * (scRate / 100) * 100) / 100;
    const total = Math.round((sub + tax + sc) * 100) / 100;
    return {
      subtotal: sub,
      taxAmount: tax,
      serviceChargeAmount: sc,
      grandTotal: total,
    };
  }, [cartItems, menu]);

  // Add Item Click
  const handleItemClick = (item: CounterItemDto) => {
    if (!item.isAvailable || (item.stockTrackingEnabled && (item.availableStock ?? 0) <= 0)) {
      return; // Unavailable
    }

    const activeModifiers = (item.modifiers || []).filter(m => m.isActive);
    if (activeModifiers.length > 0) {
      setItemForModifiers(item);
      setSelectedModIds([]);
    } else {
      addItemToCart(item, []);
    }
  };

  const addItemToCart = (item: CounterItemDto, mods: CounterModifierDto[]) => {
    const modPriceSum = mods.reduce((sum, m) => sum + m.price, 0);
    const unitPrice = item.price + modPriceSum;

    // Check if identical item (same menuItemId and same modifiers) exists in cart
    const modKey = mods.map(m => m.id).sort().join(',');
    const existingIndex = cartItems.findIndex(
      ci => ci.menuItemId === item.id && ci.selectedModifiers.map(m => m.id).sort().join(',') === modKey
    );

    if (existingIndex > -1) {
      const updated = [...cartItems];
      const existing = updated[existingIndex];
      // Stock check
      if (item.stockTrackingEnabled && item.availableStock !== null && existing.quantity + 1 > item.availableStock) {
        alert(`Cannot add more. Only ${item.availableStock} in stock.`);
        return;
      }
      const newQty = existing.quantity + 1;
      updated[existingIndex] = {
        ...existing,
        quantity: newQty,
        totalPrice: Math.round(unitPrice * newQty * 100) / 100,
      };
      setCartItems(updated);
    } else {
      const lineId = 'cart-' + Math.random().toString(36).substring(2, 9);
      setCartItems(prev => [
        ...prev,
        {
          id: lineId,
          menuItemId: item.id,
          name: item.name,
          basePrice: item.price,
          quantity: 1,
          selectedModifiers: mods,
          totalPrice: unitPrice,
        },
      ]);
    }
  };

  const updateQuantity = (cartId: string, delta: number) => {
    setCartItems(prev =>
      prev
        .map(ci => {
          if (ci.id === cartId) {
            const newQty = ci.quantity + delta;
            if (newQty <= 0) return null;

            // Optional stock limit check
            if (menu) {
              const allItems = menu.categories.flatMap(c => c.items);
              const originalItem = allItems.find(i => i.id === ci.menuItemId);
              if (
                delta > 0 &&
                originalItem?.stockTrackingEnabled &&
                originalItem.availableStock !== null &&
                newQty > originalItem.availableStock
              ) {
                alert(`Cannot add more. Only ${originalItem.availableStock} in stock.`);
                return ci;
              }
            }

            const modPrice = ci.selectedModifiers.reduce((sum, m) => sum + m.price, 0);
            const unitPrice = ci.basePrice + modPrice;
            return {
              ...ci,
              quantity: newQty,
              totalPrice: Math.round(unitPrice * newQty * 100) / 100,
            };
          }
          return ci;
        })
        .filter((ci): ci is CartLineItem => ci !== null)
    );
  };

  const removeCartItem = (cartId: string) => {
    setCartItems(prev => prev.filter(ci => ci.id !== cartId));
  };

  // Modifier Dialog Confirmation
  const confirmModifiersAndAdd = () => {
    if (!itemForModifiers) return;
    const activeMods = (itemForModifiers.modifiers || []).filter(m => m.isActive);
    const chosenMods = activeMods.filter(m => selectedModIds.includes(m.id));
    addItemToCart(itemForModifiers, chosenMods);
    setItemForModifiers(null);
    setSelectedModIds([]);
  };

  // Open Cash Modal
  const openCashCollection = () => {
    if (cartItems.length === 0) return;
    setAmountTenderedStr(grandTotal.toString());
    setSubmitError(null);
    setIsCashModalOpen(true);
  };

  // Cash Calculation
  const tenderedNum = parseFloat(amountTenderedStr) || 0;
  const changeDue = Math.max(0, Math.round((tenderedNum - grandTotal) * 100) / 100);
  const isCashSufficient = tenderedNum >= grandTotal;

  // Submit Cash Bill
  const handleSubmitBill = async () => {
    if (!isCashSufficient || isSubmitting) return;

    setIsSubmitting(true);
    setSubmitError(null);

    const payload = {
      items: cartItems.map(ci => ({
        menuItemId: ci.menuItemId,
        quantity: ci.quantity,
        modifierIds: ci.selectedModifiers.map(m => m.id),
      })),
      amountTendered: tenderedNum,
      fulfillmentType,
      customerName: customerName.trim() || undefined,
      customerPhone: customerPhone.trim() || undefined,
      idempotencyKey: idempotencyKey,
    };

    try {
      const res = await counterBillingApi.submitBill(payload);
      if (res.succeeded && res.data) {
        setCompletedBill(res.data);
        setIsCashModalOpen(false);
        // Refresh menu in background to sync current stock levels
        loadMenu();
      } else {
        setSubmitError(res.message || 'Payment processing failed. Please check the amount.');
      }
    } catch {
      setSubmitError('Unable to complete counter sale. Please retry.');
    } finally {
      setIsSubmitting(false);
    }
  };

  // Reset for Next Customer / New Bill
  const handleNewBill = () => {
    setCartItems([]);
    setCustomerName('');
    setFulfillmentType(0);
    setCustomerPhone('');
    setCompletedBill(null);
    setSubmitError(null);
    setIsCashModalOpen(false);
    setIdempotencyKey(generateIdempotencyKey());
    setTimeout(() => {
      searchInputRef.current?.focus();
    }, 100);
  };

  // Receipt Printing
  const handlePrintReceipt = () => {
    window.print();
  };

  // Past Bill Lookup
  const handleLookupBill = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!lookupOrderNumber.trim()) return;

    setLookupLoading(true);
    setLookupError(null);
    try {
      const res = await counterBillingApi.getBillByOrderNumber(lookupOrderNumber.trim().toUpperCase());
      if (res.succeeded && res.data) {
        setCompletedBill(res.data);
        setIsLookupModalOpen(false);
        setLookupOrderNumber('');
      } else {
        setLookupError(res.message || `No bill found with order number "${lookupOrderNumber.trim()}".`);
      }
    } catch {
      setLookupError('Failed to retrieve bill. Please verify the order number.');
    } finally {
      setLookupLoading(false);
    }
  };

  return (
    <AppShell title="Counter Billing">
      {/* ── SCREEN VIEW (Hidden when printing receipt) ─────────────────────── */}
      <div className="print:hidden h-[calc(100vh-6rem)] flex flex-col -m-4 sm:-m-6">
        {/* Top Action Bar */}
        <div className="bg-white border-b border-slate-200 px-4 py-2.5 flex items-center justify-between gap-3 shrink-0">
          <div className="flex items-center gap-2">
            <span className="text-sm font-bold text-slate-900 flex items-center gap-1.5">
              <Banknote className="w-4 h-4 text-emerald-600" />
              Counter POS
            </span>
            <span className="hidden sm:inline-block text-xs bg-emerald-50 text-emerald-700 font-semibold px-2 py-0.5 rounded-full border border-emerald-200">
              Walk-in Cash Sales
            </span>
          </div>

          <div className="flex items-center gap-2">
            <button
              onClick={() => setIsLookupModalOpen(true)}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold text-slate-700 bg-slate-100 hover:bg-slate-200 rounded-lg transition"
              title="Lookup past bill by Order Number"
            >
              <History className="w-3.5 h-3.5 text-slate-500" />
              Reprint Past Bill
            </button>

            <button
              onClick={handleNewBill}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 text-xs font-semibold text-emerald-700 bg-emerald-50 hover:bg-emerald-100 border border-emerald-200 rounded-lg transition"
              title="Clear cart and start next sale (F2)"
            >
              <RotateCcw className="w-3.5 h-3.5" />
              New Bill (F2)
            </button>
          </div>
        </div>

        {/* Completed Bill Banner (if just billed) */}
        {completedBill && (
          <div className="bg-emerald-600 text-white px-4 py-3 flex items-center justify-between shrink-0 shadow-md">
            <div className="flex items-center gap-3">
              <CheckCircle2 className="w-6 h-6 text-white shrink-0" />
              <div>
                <p className="text-sm font-bold">
                  Sale Completed: {completedBill.orderNumber}
                </p>
                <p className="text-xs text-emerald-100">
                  Total: {completedBill.currency || '₹'}
                  {(completedBill.total ?? 0).toFixed(2)} • Change Given:{' '}
                  {completedBill.currency || '₹'}
                  {(completedBill.changeGiven ?? 0).toFixed(2)}
                </p>
              </div>
            </div>
            <div className="flex items-center gap-2">
              <button
                onClick={handlePrintReceipt}
                className="inline-flex items-center gap-1 px-3 py-1.5 bg-white text-emerald-800 hover:bg-emerald-50 font-bold text-xs rounded-lg shadow transition"
              >
                <Printer className="w-3.5 h-3.5" />
                Print Receipt
              </button>
              <button
                onClick={handleNewBill}
                className="inline-flex items-center gap-1 px-3 py-1.5 bg-emerald-700 hover:bg-emerald-800 text-white font-bold text-xs rounded-lg transition"
              >
                Next Sale (F2)
              </button>
            </div>
          </div>
        )}

        {/* Main POS Workspace: Left Catalog + Right Cart */}
        <div className="flex-1 flex flex-col lg:flex-row overflow-hidden bg-slate-100">
          {/* ── LEFT: Catalog & Items ──────────────────────────────────────── */}
          <div className="flex-1 flex flex-col overflow-hidden border-r border-slate-200 bg-slate-50">
            {/* Search + Category Filter Header */}
            <div className="p-3 bg-white border-b border-slate-200 space-y-2.5 shrink-0">
              {/* Search Bar */}
              <div className="relative">
                <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
                <input
                  ref={searchInputRef}
                  type="text"
                  placeholder="Search items by name... (Press / to focus)"
                  value={searchQuery}
                  onChange={e => setSearchQuery(e.target.value)}
                  className="w-full pl-9 pr-8 py-2 bg-slate-50 border border-slate-200 rounded-xl text-sm text-slate-900 placeholder-slate-400 focus:outline-none focus:ring-2 focus:ring-emerald-500/30 focus:border-emerald-500 transition"
                />
                {searchQuery && (
                  <button
                    onClick={() => setSearchQuery('')}
                    className="absolute right-2.5 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600"
                  >
                    <X className="w-4 h-4" />
                  </button>
                )}
              </div>

              {/* Category Pills */}
              <div className="flex items-center gap-1.5 overflow-x-auto pb-1 scrollbar-none">
                <button
                  onClick={() => setSelectedCategoryId('ALL')}
                  className={`px-3 py-1.5 text-xs font-semibold rounded-lg whitespace-nowrap transition ${
                    selectedCategoryId === 'ALL'
                      ? 'bg-emerald-600 text-white shadow-sm'
                      : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
                  }`}
                >
                  All Items
                </button>
                {menu?.categories.map(cat => (
                  <button
                    key={cat.id}
                    onClick={() => setSelectedCategoryId(cat.id)}
                    className={`px-3 py-1.5 text-xs font-semibold rounded-lg whitespace-nowrap transition ${
                      selectedCategoryId === cat.id
                        ? 'bg-emerald-600 text-white shadow-sm'
                        : 'bg-slate-100 text-slate-600 hover:bg-slate-200'
                    }`}
                  >
                    {cat.name}
                  </button>
                ))}
              </div>
            </div>

            {/* Items Grid */}
            <div className="flex-1 overflow-y-auto p-3">
              {loading ? (
                <div className="h-64 flex flex-col items-center justify-center text-slate-400 text-sm">
                  <div className="w-8 h-8 border-2 border-emerald-500 border-t-transparent rounded-full animate-spin mb-3" />
                  Loading counter catalog...
                </div>
              ) : error ? (
                <div className="p-6 text-center text-rose-600 bg-rose-50 border border-rose-200 rounded-2xl m-4">
                  <AlertCircle className="w-6 h-6 mx-auto mb-2" />
                  <p className="font-semibold text-sm">{error}</p>
                  <button
                    onClick={loadMenu}
                    className="mt-3 px-3 py-1.5 bg-rose-600 text-white text-xs font-bold rounded-lg"
                  >
                    Retry
                  </button>
                </div>
              ) : filteredItems.length === 0 ? (
                <div className="h-64 flex flex-col items-center justify-center text-slate-400 text-sm">
                  <ShoppingBag className="w-10 h-10 mb-2 stroke-1 text-slate-300" />
                  No items match your filter.
                </div>
              ) : (
                <div className="grid grid-cols-2 sm:grid-cols-3 md:grid-cols-4 xl:grid-cols-5 gap-2.5">
                  {filteredItems.map(item => {
                    const isOutOfStock =
                      item.stockTrackingEnabled && item.availableStock !== null && item.availableStock <= 0;
                    const isUnavailable = !item.isAvailable || isOutOfStock;
                    const hasActiveMods = (item.modifiers || []).some(m => m.isActive);

                    return (
                      <button
                        key={item.id}
                        type="button"
                        disabled={isUnavailable}
                        onClick={() => handleItemClick(item)}
                        className={`group relative text-left bg-white border rounded-xl p-2.5 flex flex-col justify-between transition-all select-none shadow-sm ${
                          isUnavailable
                            ? 'opacity-50 cursor-not-allowed border-slate-200 bg-slate-50'
                            : 'hover:border-emerald-500 hover:shadow-md border-slate-200 active:scale-[0.98]'
                        }`}
                      >
                        {item.imageUrl && (
                          <div className="w-full h-20 rounded-lg overflow-hidden mb-2 bg-slate-100">
                            <img
                              src={item.imageUrl}
                              alt={item.name}
                              className="w-full h-full object-cover group-hover:scale-105 transition duration-300"
                            />
                          </div>
                        )}

                        <div className="min-w-0">
                          <p className="text-xs font-bold text-slate-900 line-clamp-2 leading-tight">
                            {item.name}
                          </p>
                          {item.description && (
                            <p className="text-[10px] text-slate-500 line-clamp-1 mt-0.5">
                              {item.description}
                            </p>
                          )}
                        </div>

                        <div className="mt-2.5 flex items-center justify-between pt-1 border-t border-slate-100">
                          <span className="text-xs font-black text-emerald-700">
                            ₹{item.price.toFixed(2)}
                          </span>

                          <div className="flex items-center gap-1">
                            {hasActiveMods && (
                              <span className="text-[9px] font-bold text-amber-700 bg-amber-50 px-1.5 py-0.5 rounded border border-amber-200">
                                Options
                              </span>
                            )}
                            {item.stockTrackingEnabled && (
                              <span
                                className={`text-[9px] font-bold px-1.5 py-0.5 rounded ${
                                  isOutOfStock
                                    ? 'bg-rose-100 text-rose-700'
                                    : (item.availableStock ?? 0) <= 5
                                    ? 'bg-amber-100 text-amber-800'
                                    : 'bg-slate-100 text-slate-600'
                                }`}
                              >
                                {isOutOfStock ? 'Sold Out' : `${item.availableStock} left`}
                              </span>
                            )}
                          </div>
                        </div>
                      </button>
                    );
                  })}
                </div>
              )}
            </div>
          </div>

          {/* ── RIGHT: Current Bill / Cart ─────────────────────────────────── */}
          <div className="w-full lg:w-96 bg-white flex flex-col shrink-0 shadow-lg border-l border-slate-200">
            {/* Cart Header */}
            <div className="px-4 py-3 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Current Sale</h3>
                <p className="text-[11px] text-slate-500">
                  {cartItems.reduce((acc, i) => acc + i.quantity, 0)} items in bill
                </p>
              </div>
              {cartItems.length > 0 && (
                <button
                  onClick={() => setCartItems([])}
                  className="text-xs text-rose-600 hover:text-rose-700 font-semibold transition"
                >
                  Clear Cart
                </button>
              )}
            </div>

            {/* Customer Details (Optional) */}
            <div className="px-4 py-2.5 bg-slate-50/70 border-b border-slate-200 grid grid-cols-2 gap-2">
                <label className="block text-sm font-semibold">
                  Order type
                  <select className="mt-1 block w-full rounded-lg border border-gray-300 bg-white p-2 text-gray-900"
                    value={fulfillmentType ?? 0}
                    onChange={event => setFulfillmentType(event.target.value === "1" ? 1 : 0)}>
                    <option value={1}>Dine in</option>
                    <option value={0}>Takeaway</option>
                  </select>
                </label>
              <input
                type="text"
                placeholder="Customer Name (optional)"
                value={customerName}
                onChange={e => setCustomerName(e.target.value)}
                className="w-full px-2.5 py-1.5 bg-white border border-slate-200 rounded-lg text-xs text-slate-900 placeholder-slate-400 focus:outline-none focus:border-emerald-500"
              />
              <input
                type="tel"
                placeholder="Phone (optional)"
                value={customerPhone}
                onChange={e => setCustomerPhone(e.target.value)}
                className="w-full px-2.5 py-1.5 bg-white border border-slate-200 rounded-lg text-xs text-slate-900 placeholder-slate-400 focus:outline-none focus:border-emerald-500"
              />
            </div>

            {/* Cart Items List */}
            <div className="flex-1 overflow-y-auto p-3 space-y-2">
              {cartItems.length === 0 ? (
                <div className="h-full flex flex-col items-center justify-center text-slate-400 text-xs text-center p-6">
                  <ShoppingBag className="w-8 h-8 mb-2 text-slate-300 stroke-1" />
                  <p className="font-semibold text-slate-600">Cart is empty</p>
                  <p className="text-slate-400 mt-0.5">Click catalog items on the left to add them to this sale</p>
                </div>
              ) : (
                cartItems.map(ci => (
                  <div
                    key={ci.id}
                    className="p-2.5 bg-slate-50 border border-slate-200 rounded-xl flex items-start justify-between gap-2"
                  >
                    <div className="min-w-0 flex-1">
                      <p className="text-xs font-bold text-slate-900 truncate leading-snug">
                        {ci.name}
                      </p>
                      {ci.selectedModifiers.length > 0 && (
                        <p className="text-[10px] text-slate-500 mt-0.5 leading-tight">
                          + {ci.selectedModifiers.map(m => `${m.name} (₹${m.price})`).join(', ')}
                        </p>
                      )}
                      <p className="text-xs font-semibold text-slate-600 mt-1">
                        ₹{(ci.totalPrice / ci.quantity).toFixed(2)} each
                      </p>
                    </div>

                    <div className="flex flex-col items-end gap-1.5 shrink-0">
                      <span className="text-xs font-black text-slate-900">
                        ₹{ci.totalPrice.toFixed(2)}
                      </span>

                      <div className="flex items-center gap-1 bg-white border border-slate-200 rounded-lg p-0.5">
                        <button
                          type="button"
                          onClick={() => updateQuantity(ci.id, -1)}
                          className="w-5 h-5 flex items-center justify-center text-slate-600 hover:text-slate-900 hover:bg-slate-100 rounded"
                        >
                          <Minus className="w-3 h-3" />
                        </button>
                        <span className="text-xs font-bold text-slate-900 w-5 text-center">
                          {ci.quantity}
                        </span>
                        <button
                          type="button"
                          onClick={() => updateQuantity(ci.id, 1)}
                          className="w-5 h-5 flex items-center justify-center text-slate-600 hover:text-slate-900 hover:bg-slate-100 rounded"
                        >
                          <Plus className="w-3 h-3" />
                        </button>
                        <button
                          type="button"
                          onClick={() => removeCartItem(ci.id)}
                          className="w-5 h-5 flex items-center justify-center text-rose-500 hover:text-rose-700 hover:bg-rose-50 rounded ml-1"
                        >
                          <Trash2 className="w-3 h-3" />
                        </button>
                      </div>
                    </div>
                  </div>
                ))
              )}
            </div>

            {/* Bill Summary & Collect Cash Action */}
            <div className="p-4 bg-slate-50 border-t border-slate-200 space-y-2.5 shrink-0">
              <div className="space-y-1.5 text-xs text-slate-600">
                <div className="flex justify-between">
                  <span>Subtotal</span>
                  <span className="font-semibold text-slate-900">₹{subtotal.toFixed(2)}</span>
                </div>
                {menu?.taxEnabled && (
                  <div className="flex justify-between">
                    <span>Tax ({menu.taxRate}%)</span>
                    <span className="font-semibold text-slate-900">₹{taxAmount.toFixed(2)}</span>
                  </div>
                )}
                {menu?.serviceChargeEnabled && (
                  <div className="flex justify-between">
                    <span>Service Charge ({menu.serviceChargeRate}%)</span>
                    <span className="font-semibold text-slate-900">₹{serviceChargeAmount.toFixed(2)}</span>
                  </div>
                )}
                <div className="flex justify-between text-base font-black text-slate-900 pt-2 border-t border-slate-200">
                  <span>Grand Total</span>
                  <span className="text-emerald-700">₹{grandTotal.toFixed(2)}</span>
                </div>
              </div>

              <button
                type="button"
                disabled={cartItems.length === 0}
                onClick={openCashCollection}
                className="w-full py-3 bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 disabled:pointer-events-none text-white font-bold text-sm rounded-xl shadow-md transition flex items-center justify-center gap-2 cursor-pointer"
              >
                <Banknote className="w-5 h-5" />
                Collect Cash (₹{grandTotal.toFixed(2)})
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* ── MODIFIER SELECTION MODAL ────────────────────────────────────────── */}
      {itemForModifiers && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 backdrop-blur-xs flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl max-w-sm w-full p-5 shadow-2xl border border-slate-200 animate-in fade-in zoom-in-95 duration-150">
            <div className="flex items-start justify-between pb-3 border-b border-slate-100">
              <div>
                <h4 className="text-base font-bold text-slate-900">{itemForModifiers.name}</h4>
                <p className="text-xs text-slate-500">Base Price: ₹{itemForModifiers.price.toFixed(2)}</p>
              </div>
              <button
                onClick={() => setItemForModifiers(null)}
                className="text-slate-400 hover:text-slate-600 p-1"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="py-4 space-y-2 max-h-60 overflow-y-auto">
              <p className="text-xs font-semibold text-slate-700 uppercase tracking-wider mb-2">
                Available Add-ons / Modifiers
              </p>
              {(itemForModifiers.modifiers || [])
                .filter(m => m.isActive)
                .map(mod => {
                  const isChecked = selectedModIds.includes(mod.id);
                  return (
                    <label
                      key={mod.id}
                      className={`flex items-center justify-between p-2.5 rounded-xl border cursor-pointer transition select-none ${
                        isChecked
                          ? 'bg-emerald-50 border-emerald-300 text-emerald-900'
                          : 'bg-white border-slate-200 hover:bg-slate-50 text-slate-800'
                      }`}
                    >
                      <div className="flex items-center gap-2.5">
                        <input
                          type="checkbox"
                          checked={isChecked}
                          onChange={() => {
                            setSelectedModIds(prev =>
                              isChecked ? prev.filter(id => id !== mod.id) : [...prev, mod.id]
                            );
                          }}
                          className="w-4 h-4 rounded text-emerald-600 focus:ring-emerald-500"
                        />
                        <span className="text-xs font-semibold">{mod.name}</span>
                      </div>
                      <span className="text-xs font-bold text-slate-900">+₹{mod.price.toFixed(2)}</span>
                    </label>
                  );
                })}
            </div>

            <div className="pt-3 border-t border-slate-100 flex gap-2">
              <button
                type="button"
                onClick={() => setItemForModifiers(null)}
                className="flex-1 py-2 text-xs font-semibold text-slate-600 bg-slate-100 hover:bg-slate-200 rounded-xl"
              >
                Cancel
              </button>
              <button
                type="button"
                onClick={confirmModifiersAndAdd}
                className="flex-1 py-2 text-xs font-bold text-white bg-emerald-600 hover:bg-emerald-700 rounded-xl"
              >
                Add to Cart
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ── CASH PAYMENT MODAL ─────────────────────────────────────────────── */}
      {isCashModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-900/60 backdrop-blur-xs flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl max-w-md w-full p-6 shadow-2xl border border-slate-200 animate-in fade-in zoom-in-95 duration-150">
            <div className="flex items-center justify-between pb-3 border-b border-slate-100">
              <div className="flex items-center gap-2">
                <Banknote className="w-5 h-5 text-emerald-600" />
                <h3 className="text-base font-bold text-slate-900">Collect Cash</h3>
              </div>
              <button
                onClick={() => setIsCashModalOpen(false)}
                className="text-slate-400 hover:text-slate-600"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {submitError && (
              <div className="mt-3 p-3 bg-rose-50 border border-rose-200 rounded-xl text-xs text-rose-700 flex items-center gap-2">
                <AlertCircle className="w-4 h-4 shrink-0" />
                <span>{submitError}</span>
              </div>
            )}

            <div className="py-4 space-y-4">
              {/* Grand Total Display */}
              <div className="bg-slate-50 p-4 rounded-xl text-center border border-slate-200">
                <p className="text-xs font-semibold text-slate-500 uppercase tracking-wider">
                  Amount Due
                </p>
                <p className="text-3xl font-black text-slate-900 mt-1">₹{grandTotal.toFixed(2)}</p>
              </div>

              {/* Amount Tendered Input */}
              <div>
                <label className="text-xs font-bold text-slate-700 block mb-1.5">
                  Cash Received From Customer (₹)
                </label>
                <input
                  type="number"
                  step="any"
                  min={grandTotal}
                  autoFocus
                  value={amountTenderedStr}
                  onChange={e => setAmountTenderedStr(e.target.value)}
                  className="w-full text-2xl font-black text-slate-900 px-4 py-2.5 bg-white border-2 border-slate-300 rounded-xl focus:outline-none focus:border-emerald-500 text-center"
                />
              </div>

              {/* Quick Cash Chips */}
              <div className="flex flex-wrap gap-1.5 justify-center">
                <button
                  type="button"
                  onClick={() => setAmountTenderedStr(grandTotal.toString())}
                  className="px-2.5 py-1 text-xs font-bold bg-slate-100 hover:bg-slate-200 text-slate-800 rounded-lg"
                >
                  Exact (₹{grandTotal.toFixed(2)})
                </button>
                {[
                  Math.ceil(grandTotal / 50) * 50,
                  Math.ceil(grandTotal / 100) * 100,
                  500,
                  1000,
                  2000,
                ]
                  .filter((v, i, a) => v >= grandTotal && a.indexOf(v) === i)
                  .slice(0, 4)
                  .map(val => (
                    <button
                      key={val}
                      type="button"
                      onClick={() => setAmountTenderedStr(val.toString())}
                      className="px-2.5 py-1 text-xs font-bold bg-emerald-50 hover:bg-emerald-100 text-emerald-800 rounded-lg border border-emerald-200"
                    >
                      ₹{val}
                    </button>
                  ))}
              </div>

              {/* Change Calculation */}
              <div
                className={`p-3 rounded-xl border flex items-center justify-between ${
                  isCashSufficient
                    ? 'bg-emerald-50 border-emerald-200 text-emerald-900'
                    : 'bg-rose-50 border-rose-200 text-rose-800'
                }`}
              >
                <span className="text-xs font-bold">
                  {isCashSufficient ? 'Change Due to Customer' : 'Shortage (Insufficient Cash)'}
                </span>
                <span className="text-lg font-black">
                  {isCashSufficient
                    ? `₹${changeDue.toFixed(2)}`
                    : `₹${(grandTotal - tenderedNum).toFixed(2)}`}
                </span>
              </div>
            </div>

            <div className="pt-3 border-t border-slate-100 flex gap-2">
              <button
                type="button"
                disabled={isSubmitting}
                onClick={() => setIsCashModalOpen(false)}
                className="flex-1 py-2.5 text-xs font-semibold text-slate-600 bg-slate-100 hover:bg-slate-200 rounded-xl transition"
              >
                Cancel
              </button>
              <button
                type="button"
                disabled={!isCashSufficient || isSubmitting}
                onClick={handleSubmitBill}
                className="flex-1 py-2.5 text-xs font-bold text-white bg-emerald-600 hover:bg-emerald-700 disabled:opacity-50 disabled:pointer-events-none rounded-xl transition shadow-md flex items-center justify-center gap-1.5"
              >
                {isSubmitting ? (
                  <>
                    <div className="w-4 h-4 border-2 border-white border-t-transparent rounded-full animate-spin" />
                    Recording Sale...
                  </>
                ) : (
                  <>
                    <CheckCircle2 className="w-4 h-4" />
                    Confirm Cash Sale
                  </>
                )}
              </button>
            </div>
          </div>
        </div>
      )}

      {/* ── PAST BILL LOOKUP MODAL ─────────────────────────────────────────── */}
      {isLookupModalOpen && (
        <div className="fixed inset-0 z-50 bg-slate-900/60 backdrop-blur-xs flex items-center justify-center p-4">
          <form
            onSubmit={handleLookupBill}
            className="bg-white rounded-2xl max-w-sm w-full p-5 shadow-2xl border border-slate-200 animate-in fade-in zoom-in-95 duration-150"
          >
            <div className="flex items-center justify-between pb-3 border-b border-slate-100">
              <h4 className="text-base font-bold text-slate-900">Reprint Past Bill</h4>
              <button
                type="button"
                onClick={() => setIsLookupModalOpen(false)}
                className="text-slate-400 hover:text-slate-600"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            {lookupError && (
              <div className="mt-3 p-2.5 bg-rose-50 border border-rose-200 rounded-lg text-xs text-rose-700">
                {lookupError}
              </div>
            )}

            <div className="py-4">
              <label className="text-xs font-semibold text-slate-700 block mb-1.5">
                Order Number (e.g. ORD-1001)
              </label>
              <input
                type="text"
                autoFocus
                placeholder="ORD-XXXX"
                value={lookupOrderNumber}
                onChange={e => setLookupOrderNumber(e.target.value)}
                className="w-full px-3 py-2 bg-slate-50 border border-slate-300 rounded-xl text-sm font-bold text-slate-900 uppercase focus:outline-none focus:border-emerald-500"
              />
            </div>

            <div className="pt-2 flex gap-2">
              <button
                type="button"
                onClick={() => setIsLookupModalOpen(false)}
                className="flex-1 py-2 text-xs font-semibold text-slate-600 bg-slate-100 hover:bg-slate-200 rounded-xl"
              >
                Cancel
              </button>
              <button
                type="submit"
                disabled={lookupLoading || !lookupOrderNumber.trim()}
                className="flex-1 py-2 text-xs font-bold text-white bg-slate-900 hover:bg-slate-800 disabled:opacity-50 rounded-xl flex items-center justify-center gap-1.5"
              >
                {lookupLoading ? 'Searching...' : 'Find & Print'}
              </button>
            </div>
          </form>
        </div>
      )}

      {/* ── THERMAL RECEIPT PRINT TEMPLATE (80mm width standard) ──────────── */}
      {completedBill && (
        <div className="hidden print:block text-black bg-white p-2 font-mono text-xs w-[80mm] mx-auto leading-tight">
          <div className="text-center pb-2 border-b border-black border-dashed">
            <h2 className="text-base font-bold uppercase tracking-wider">
              {completedBill.restaurantName}
            </h2>
            {completedBill.restaurantAddress && (
              <p className="text-[10px] mt-0.5">
                {completedBill.restaurantAddress}
              </p>
            )}
            {completedBill.restaurantPhone && (
              <p className="text-[10px]">
                Tel: {completedBill.restaurantPhone}
              </p>
            )}
            <p className="text-sm font-bold mt-1">CASH RECEIPT</p>
          </div>

          <div className="py-2 border-b border-black border-dashed space-y-0.5 text-[11px]">
            <div className="flex justify-between">
              <span>Bill No:</span>
              <span className="font-bold">{completedBill.orderNumber}</span>
            </div>
            <div className="flex justify-between">
              <span>Date:</span>
              <span>
                {new Date(completedBill.paidAtUtc).toLocaleString()}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Cashier:</span>
              <span>{completedBill.cashierName || 'Staff'}</span>
            </div>
            {completedBill.fulfillmentType && <p>Order type: {completedBill.fulfillmentType === "DineIn" ? "Dine in" : "Takeaway"}</p>}
            {completedBill.customerName && (
              <div className="flex justify-between">
                <span>Customer:</span>
                <span>{completedBill.customerName}</span>
              </div>
            )}
            {completedBill.customerPhone && (
              <div className="flex justify-between">
                <span>Phone:</span>
                <span>{completedBill.customerPhone}</span>
              </div>
            )}
          </div>

          {/* Line Items */}
          <div className="py-2 border-b border-black border-dashed">
            <div className="flex justify-between font-bold text-[11px] pb-1 border-b border-black border-dotted mb-1">
              <span>Item</span>
              <span>Qty x Price</span>
              <span>Total</span>
            </div>
            {(completedBill.items || []).map((item, idx) => (
              <div key={idx} className="mb-1 text-[11px]">
                <div className="flex justify-between font-semibold">
                  <span className="truncate max-w-[40mm]">
                    {item.itemName}
                  </span>
                  <span>
                    {item.quantity} x ₹{item.unitPrice.toFixed(2)}
                  </span>
                  <span>₹{item.lineTotal.toFixed(2)}</span>
                </div>
                {(item.modifiers || []).map((mod, mIdx) => (
                  <div key={mIdx} className="text-[9px] text-gray-700 pl-2 flex justify-between">
                    <span>+ {mod.name}</span>
                    <span>₹{mod.price.toFixed(2)}</span>
                  </div>
                ))}
              </div>
            ))}
          </div>

          {/* Pricing Totals */}
          <div className="py-2 border-b border-black border-dashed space-y-1 text-[11px]">
            <div className="flex justify-between">
              <span>Subtotal:</span>
              <span>₹{completedBill.subtotal.toFixed(2)}</span>
            </div>
            {(completedBill.tax ?? 0) > 0 && (
              <div className="flex justify-between">
                <span>Tax:</span>
                <span>₹{completedBill.tax.toFixed(2)}</span>
              </div>
            )}
            {(completedBill.serviceCharge ?? 0) > 0 && (
              <div className="flex justify-between">
                <span>Service Charge:</span>
                <span>
                  ₹{completedBill.serviceCharge.toFixed(2)}
                </span>
              </div>
            )}
            <div className="flex justify-between text-sm font-bold pt-1 border-t border-black border-dotted">
              <span>TOTAL:</span>
              <span>₹{completedBill.total.toFixed(2)}</span>
            </div>
            <div className="flex justify-between">
              <span>Cash Tendered:</span>
              <span>
                ₹{completedBill.amountTendered.toFixed(2)}
              </span>
            </div>
            <div className="flex justify-between font-bold text-xs">
              <span>Change Due:</span>
              <span>
                ₹{completedBill.changeGiven.toFixed(2)}
              </span>
            </div>
          </div>

          <div className="pt-3 text-center text-[10px]">
            <p>Thank you for visiting!</p>
            <p className="mt-0.5">Please visit us again.</p>
          </div>
        </div>
      )}
    </AppShell>
  );
};
