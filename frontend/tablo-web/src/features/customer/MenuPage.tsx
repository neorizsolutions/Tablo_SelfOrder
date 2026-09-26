import { useState, useEffect, useRef } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicMenu, createPublicOrder } from '../../services/api';
import type { PublicMenuResponse, PublicMenuCategoryResponse, PublicMenuItemResponse } from '../../services/api';
import { useCart } from '../../hooks/useCart';
import { ENV } from '../../app/config/env';
import './MenuPage.css';

export default function MenuPage() {
  const { qrToken } = useParams<{ qrToken: string }>();
  const navigate = useNavigate();
  const [menu, setMenu] = useState<PublicMenuResponse | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [activeCategory, setActiveCategory] = useState<string | null>(null);
  const [showCart, setShowCart] = useState(false);
  const [selectedItemForModal, setSelectedItemForModal] = useState<PublicMenuItemResponse | null>(null);
  const [selectedModifiers, setSelectedModifiers] = useState<Set<string>>(new Set());
  const categoryRefs = useRef<Record<string, HTMLElement | null>>({});

  const { items, addItem, removeItem, subtotal, totalItems, idempotencyToken } = useCart(qrToken);

  const [customerName, setCustomerName] = useState(() => localStorage.getItem('tablo_customer_name') || '');
  const [customerPhone, setCustomerPhone] = useState(() => localStorage.getItem('tablo_customer_phone') || '');
  const [isPlacingOrder, setIsPlacingOrder] = useState(false);
  const [checkoutError, setCheckoutError] = useState<string | null>(null);
  const [showReservationConfirm, setShowReservationConfirm] = useState(false);

  useEffect(() => {
    if (!qrToken) return;
    fetchPublicMenu(qrToken).then(res => {
      if (res.succeeded && res.data) {
        setMenu(res.data);
        if (res.data.categories.length > 0) {
          setActiveCategory(res.data.categories[0].id);
        }
      } else {
        setError(res.message ?? 'Invalid or expired QR code.');
      }
      setLoading(false);
    });
  }, [qrToken]);

  // Real-time SignalR inventory updates & client-side expiration reconciliation
  const activeTimeouts = useRef<ReturnType<typeof setTimeout>[]>([]);

  useEffect(() => {
    if (!qrToken) return;
    
    let connection: any = null;
    let isMounted = true;

    async function initSignalR() {
      try {
        const { HubConnectionBuilder, LogLevel } = await import('@microsoft/signalr');
        const signalRUrl = ENV.SIGNALR_BASE_URL || '';
        
        connection = new HubConnectionBuilder()
          .withUrl(`${signalRUrl}/hubs/inventory`)
          .withAutomaticReconnect()
          .configureLogging(LogLevel.Information)
          .build();

        await connection.start();
        if (!isMounted) return;
        
        await connection.invoke('JoinRestaurantGroup', qrToken);
        
        connection.on('InventoryAvailabilityChanged', (evt: any) => {
          setMenu(prev => {
            if (!prev) return prev;
            return {
              ...prev,
              categories: prev.categories.map(c => ({
                ...c,
                items: c.items.map(i => i.id === evt.menuItemId ? { ...i, availableStock: evt.availableStock } : i)
              }))
            };
          });

          // Client-side reconciliation for pending expirations
          if (evt.pendingReservations && Array.isArray(evt.pendingReservations)) {
            evt.pendingReservations.forEach((res: any) => {
              const expiresAt = new Date(res.expiresAtUtc).getTime();
              const delay = expiresAt - Date.now();
              if (delay > 0) {
                const timeoutId = setTimeout(() => {
                  setMenu(prev => {
                    if (!prev) return prev;
                    return {
                      ...prev,
                      categories: prev.categories.map(c => ({
                        ...c,
                        items: c.items.map(i => {
                          if (i.id === evt.menuItemId && typeof i.availableStock === 'number') {
                            return { ...i, availableStock: i.availableStock + res.quantity };
                          }
                          return i;
                        })
                      }))
                    };
                  });
                }, delay);
                activeTimeouts.current.push(timeoutId);
              }
            });
          }
        });

        connection.onreconnected(() => {
          fetchPublicMenu(qrToken!).then(res => {
            if (res.succeeded && res.data && isMounted) setMenu(res.data);
          });
        });
      } catch (err) { console.error(err);
        // SignalR init failed
      }
    }

    initSignalR();

    return () => {
      isMounted = false;
      if (connection) connection.stop();
      activeTimeouts.current.forEach(clearTimeout);
      activeTimeouts.current = [];
    };
  }, [qrToken]);

  function scrollToCategory(id: string) {
    setActiveCategory(id);
    categoryRefs.current[id]?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function getItemQty(id: string) {
    return items.filter(i => i.id === id).reduce((sum, i) => sum + i.quantity, 0);
  }

  function handleAddClick(item: PublicMenuItemResponse) {
    if (item.stockTrackingEnabled) {
      const currentStock = item.availableStock ?? item.stockQuantity;
      if (currentStock !== null) {
        const qty = getItemQty(item.id);
        if (qty >= currentStock) {
          alert(`Only ${currentStock} available.`);
          return;
        }
      }
    }

    if (item.modifiers && item.modifiers.length > 0) {
      setSelectedItemForModal(item);
      setSelectedModifiers(new Set());
    } else {
      addItem({ id: item.id, name: item.name, basePrice: item.price, image: item.image, selectedModifiers: [] });
    }
  }

  function handleModalAddToCart() {
    if (!selectedItemForModal) return;
    
    if (selectedItemForModal.stockTrackingEnabled) {
      const currentStock = selectedItemForModal.availableStock ?? selectedItemForModal.stockQuantity;
      if (currentStock !== null) {
        const qty = getItemQty(selectedItemForModal.id);
        if (qty >= currentStock) {
          alert(`Only ${currentStock} available.`);
          return;
        }
      }
    }
    if (!selectedItemForModal) return;
    
    const mods = (selectedItemForModal.modifiers || [])
      .filter(m => selectedModifiers.has(m.id))
      .map(m => ({ id: m.id, name: m.name, price: m.price }));
      
    addItem({ 
      id: selectedItemForModal.id, 
      name: selectedItemForModal.name, 
      basePrice: selectedItemForModal.price, 
      image: selectedItemForModal.image, 
      selectedModifiers: mods 
    });
    setSelectedItemForModal(null);
  }

  function toggleModifier(modId: string) {
    const next = new Set(selectedModifiers);
    if (next.has(modId)) next.delete(modId);
    else next.add(modId);
    setSelectedModifiers(next);
  }

  const handleCheckout = () => {
    if (!customerName.trim() || !customerPhone.trim()) {
      setCheckoutError('Please provide your name and phone number.');
      return;
    }
    if (!qrToken || !menu) return;

    // Phase 6: Checkout Validation against frontend-authoritative state
    for (const cartItem of items) {
      const itemDef = menu.categories.flatMap(c => c.items).find(x => x.id === cartItem.id);
      if (itemDef?.stockTrackingEnabled) {
        const currentStock = itemDef.availableStock ?? itemDef.stockQuantity;
        if (currentStock !== null && cartItem.quantity > currentStock) {
          setCheckoutError(`Only ${currentStock} × ${itemDef.name} are currently available. Please reduce the quantity.`);
          setShowCart(true);
          return;
        }
      }
    }
    
    setCheckoutError(null);
    setShowReservationConfirm(true);
  };

  const executeReservation = async () => {
    localStorage.setItem('tablo_customer_name', customerName.trim());
    localStorage.setItem('tablo_customer_phone', customerPhone.trim());
    
    setIsPlacingOrder(true);
    setCheckoutError(null);
    
    try {
      const res = await createPublicOrder(
        qrToken!,
        items.map(i => ({ 
          menuItemId: i.id, 
          quantity: i.quantity,
          modifierIds: i.selectedModifiers?.map(m => m.id) || [] 
        })),
        customerName.trim(),
        customerPhone.trim(),
        idempotencyToken
      );

      if (!res.succeeded || !res.data) {
        setCheckoutError(res.message ?? 'Failed to reserve items. Please try again.');
        setIsPlacingOrder(false);
        setShowReservationConfirm(false);
        return;
      }

      const order = res.data;
      navigate(`/order/checkout/${qrToken}/${order.publicOrderToken}`);
    } catch (e: any) {
      setCheckoutError(e.message || 'An unexpected error occurred.');
      setIsPlacingOrder(false);
      setShowReservationConfirm(false);
    }
  };

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-gray-50 text-gray-500 gap-4">
        <div className="mp-spinner" />
        <p className="animate-pulse">Loading menu…</p>
      </div>
    );
  }

  if (error || !menu) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-gray-50 text-gray-500 p-6 text-center">
        <div className="text-5xl mb-4">⚠️</div>
        <h2 className="text-2xl font-bold text-gray-900 mb-2">Oops!</h2>
        <p className="max-w-xs">{error ?? 'Something went wrong.'}</p>
      </div>
    );
  }

  return (
    <div className="mp-root">
      {/* Header */}
      <header className="relative pt-8 pb-6 px-5 bg-gradient-to-b from-green-50 to-white border-b border-gray-200 shadow-sm z-10">
        <div className="flex items-center gap-4 relative z-10">
          {menu.restaurantLogo && (
            <img src={menu.restaurantLogo} alt="Logo" className="w-14 h-14 rounded-2xl object-cover border border-gray-200 shadow-lg" />
          )}
          <div className="flex flex-col justify-center">
            <h1 className="text-xl font-extrabold text-gray-900 tracking-tight leading-tight">{menu.restaurantName}</h1>
            {menu.tableNumber && (
              <div className="flex items-center gap-1.5 mt-1">
                <span className="text-xs bg-green-600/10 text-green-600 font-semibold px-2 py-0.5 rounded-full border border-green-600/20">
                  Table {menu.tableNumber}
                </span>
              </div>
            )}
          </div>
        </div>
      </header>

      {/* Category Nav */}
      <nav className="sticky top-0 z-40 bg-white/95 backdrop-blur-md border-b border-gray-200 shadow-sm">
        <div className="flex gap-2 px-5 py-3 overflow-x-auto hide-scrollbar scroll-smooth">
          {menu.categories.map(cat => (
            <button
              key={cat.id}
              className={`flex-shrink-0 px-4 py-1.5 rounded-full text-sm font-semibold transition-all ${
                activeCategory === cat.id
                  ? 'bg-green-600 text-white shadow-md shadow-green-500/20'
                  : 'bg-white text-gray-500 border border-gray-200 hover:text-gray-900'
              }`}
              onClick={() => scrollToCategory(cat.id)}
            >
              {cat.name}
            </button>
          ))}
        </div>
      </nav>

      {/* Menu Items */}
      <main className="px-5 max-w-2xl mx-auto">
        {menu.categories.map((cat: PublicMenuCategoryResponse) => (
          <section
            key={cat.id}
            className="mp-category-section py-6 border-b border-gray-100 last:border-0"
            ref={el => { categoryRefs.current[cat.id] = el; }}
          >
            <h2 className="text-xl font-bold text-gray-900 mb-1 tracking-tight">{cat.name}</h2>
            {cat.description && <p className="text-sm text-gray-500 mb-4">{cat.description}</p>}
            
            <div className="flex flex-col gap-4 mt-4">
              {(() => {
                const availableItems = cat.items.filter(i => {
                  const currentStock = i.availableStock ?? i.stockQuantity;
                  return !i.stockTrackingEnabled || currentStock === null || currentStock > 0;
                });
                const soldOutItems = cat.items.filter(i => {
                  const currentStock = i.availableStock ?? i.stockQuantity;
                  return i.stockTrackingEnabled && currentStock !== null && currentStock <= 0;
                });

                const renderItem = (item: PublicMenuItemResponse, isSoldOut: boolean) => {
                  const qty = getItemQty(item.id);
                  const currentStock = item.availableStock ?? item.stockQuantity;
                  const isLowStock = !isSoldOut && item.stockTrackingEnabled && currentStock !== null && item.lowStockThreshold !== null && currentStock <= item.lowStockThreshold;

                  return (
                    <div key={item.id} className={`flex gap-4 p-4 rounded-2xl bg-white border border-gray-200 transition-all ${isSoldOut ? 'mp-item-card-sold-out' : 'hover:border-gray-200 hover:bg-white'}`}>
                      {item.image && (
                        <div className="w-24 h-24 flex-shrink-0 rounded-xl overflow-hidden bg-gray-100 border border-gray-200">
                          <img src={item.image} alt={item.name} className="w-full h-full object-cover" />
                        </div>
                      )}
                      
                      <div className="flex flex-col flex-1 justify-between py-0.5">
                        <div>
                          <div className="flex justify-between items-start gap-2">
                            <h3 className="font-semibold text-gray-900 leading-snug">{item.name}</h3>
                            {isLowStock && (
                              <span className="text-[10px] font-bold text-amber-600 bg-amber-50 px-1.5 py-0.5 rounded border border-amber-200 whitespace-nowrap">
                                Only {currentStock} left
                              </span>
                            )}
                          </div>
                          {item.description && (
                            <p className="text-xs text-gray-500 mt-1 line-clamp-2 leading-relaxed">{item.description}</p>
                          )}
                        </div>
                        
                        <div className="flex justify-between items-center mt-3">
                          <p className="font-bold text-gray-900">
                            {menu.currency} {item.price.toFixed(2)}
                          </p>
                          
                          {isSoldOut ? (
                            <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider bg-gray-100 px-2 py-1 rounded">Sold Out</span>
                          ) : qty === 0 ? (
                            <button
                              className="px-4 py-1.5 bg-green-600 text-white text-sm font-bold rounded-full shadow-sm shadow-green-500/20 active:scale-95 transition-transform"
                              onClick={() => handleAddClick(item)}
                            >
                              ADD
                            </button>
                          ) : (
                            <div className="flex items-center gap-1 bg-gray-100 border border-green-600/30 rounded-full px-1 py-1">
                              {/* Minus Button for Main Menu Card */}
                              <button
                                className="w-6 h-6 flex items-center justify-center bg-gray-200 text-gray-900 rounded-full font-bold leading-none disabled:opacity-40 active:scale-95 transition-transform"
                                onClick={() => {
                                  // Find the first cart item matching this menu item ID and remove one quantity
                                  // This is a simplified approach; if there are multiple modifiers, it removes from the first one found
                                  const cartItem = items.find(i => i.id === item.id);
                                  if (cartItem) removeItem(cartItem.cartItemId);
                                }}
                              >
                                −
                              </button>
                              <span className="text-sm font-bold text-green-600 px-2 min-w-[20px] text-center">{qty}</span>
                              <button
                                className="w-6 h-6 flex items-center justify-center bg-green-600 text-white rounded-full font-bold leading-none disabled:opacity-40 active:scale-95 transition-transform"
                                disabled={item.stockTrackingEnabled && currentStock !== null && qty >= currentStock}
                                onClick={() => handleAddClick(item)}
                              >
                                +
                              </button>
                            </div>
                          )}
                        </div>
                      </div>
                    </div>
                  );
                };

                return (
                  <>
                    {availableItems.map(item => renderItem(item, false))}
                    {soldOutItems.length > 0 && (
                      <div className="mt-4 pt-4 border-t border-gray-100">
                        <h4 className="text-xs font-bold text-gray-500 uppercase tracking-wider mb-3 pl-1">Currently Unavailable</h4>
                        <div className="flex flex-col gap-3">
                          {soldOutItems.map(item => renderItem(item, true))}
                        </div>
                      </div>
                    )}
                  </>
                );
              })()}
            </div>
          </section>
        ))}
      </main>

      {/* Cart Drawer */}
      {showCart && (
        <div className="mp-cart-overlay fixed inset-0 bg-black/70 backdrop-blur-sm z-50 flex items-end sm:items-center sm:justify-center" onClick={() => setShowCart(false)}>
          <div className="mp-cart-drawer w-full max-w-md bg-white border border-gray-200 sm:rounded-3xl rounded-t-3xl p-5 max-h-[85vh] flex flex-col shadow-2xl" onClick={e => e.stopPropagation()}>
            <div className="flex justify-between items-center mb-5 pb-4 border-b border-gray-200">
              <h3 className="text-xl font-bold text-gray-900 tracking-tight">Your Order</h3>
              <button className="w-8 h-8 flex items-center justify-center rounded-full bg-gray-100 text-gray-500 hover:text-gray-900 transition-colors" onClick={() => setShowCart(false)}>✕</button>
            </div>
            
            <div className="flex-1 overflow-y-auto hide-scrollbar space-y-4">
              {items.length === 0 ? (
                <div className="py-10 text-center text-gray-500">
                  <span className="text-4xl block mb-2">🍽️</span>
                  <p>Your cart is empty</p>
                </div>
              ) : (
                items.map(i => (
                  <div key={i.cartItemId} className="flex gap-3 p-3 rounded-2xl bg-gray-50 border border-gray-200">
                    {/* Item Image */}
                    {i.image ? (
                      <img src={i.image} alt={i.name} className="w-16 h-16 rounded-xl object-cover border border-gray-200 flex-shrink-0 bg-gray-100" />
                    ) : (
                      <div className="w-16 h-16 rounded-xl border border-gray-200 flex-shrink-0 bg-gray-100 flex items-center justify-center">
                        <span className="text-xl">🍽️</span>
                      </div>
                    )}
                    
                    {/* Item Details */}
                    <div className="flex flex-col flex-1 justify-between min-w-0">
                      <div className="flex justify-between items-start gap-2">
                        <span className="font-semibold text-gray-900 truncate">{i.name}</span>
                        <span className="font-bold text-green-600 whitespace-nowrap">{menu.currency} {(i.price * i.quantity).toFixed(2)}</span>
                      </div>
                      {i.selectedModifiers.length > 0 && (
                        <div className="flex flex-wrap gap-1.5 mt-1">
                          {i.selectedModifiers.map(m => (
                            <span key={m.id} className="text-[10px] font-medium text-gray-500 bg-gray-100 px-1.5 py-0.5 rounded border border-gray-200">+{m.name}</span>
                          ))}
                        </div>
                      )}
                      <div className="flex flex-col items-end gap-1">
                        {(() => {
                          const itemDef = menu.categories.flatMap(c => c.items).find(x => x.id === i.id);
                          const currentStock = itemDef ? (itemDef.availableStock ?? itemDef.stockQuantity) : null;
                          const isExceeding = itemDef?.stockTrackingEnabled && currentStock !== null && i.quantity > currentStock;
                          
                          return (
                            <>
                              {isExceeding && (
                                <span className="text-xs font-bold text-red-400 bg-red-400/10 px-2 py-0.5 rounded border border-red-500/20">
                                  Only {currentStock} available
                                </span>
                              )}
                              <div className="flex items-center gap-4 mt-1 bg-gray-100 rounded-full px-1 py-1">
                                <button className="w-7 h-7 flex items-center justify-center text-gray-700 hover:text-gray-900 hover:bg-gray-200 rounded-full transition-colors" onClick={() => removeItem(i.cartItemId)}>−</button>
                                <span className={`font-bold text-sm w-4 text-center ${isExceeding ? 'text-red-400' : ''}`}>{i.quantity}</span>
                                <button 
                                  className="w-7 h-7 flex items-center justify-center text-gray-700 hover:text-gray-900 hover:bg-gray-200 rounded-full transition-colors disabled:opacity-30 disabled:hover:bg-transparent disabled:hover:text-gray-700" 
                                  disabled={itemDef?.stockTrackingEnabled && currentStock !== null && getItemQty(i.id) >= currentStock}
                                  onClick={() => addItem({ id: i.id, name: i.name, basePrice: i.basePrice, image: i.image, selectedModifiers: i.selectedModifiers })}
                                >
                                  +
                                </button>
                              </div>
                            </>
                          );
                        })()}
                      </div>
                    </div>
                  </div>
                ))
              )}
            </div>
            
            {items.length > 0 && (
              <div className="pt-5 mt-4 border-t border-gray-200 space-y-4">
                
                {/* Customer Details Form inside Cart */}
                <div className="bg-gray-50 p-4 rounded-2xl border border-gray-200">
                  <h4 className="text-sm font-bold text-gray-500 mb-3 uppercase tracking-wider">Your Details</h4>
                  <div className="space-y-3">
                    <div>
                      <input 
                        type="text" 
                        value={customerName} 
                        onChange={e => setCustomerName(e.target.value)} 
                        placeholder="Name"
                        className="w-full bg-white border border-gray-200 rounded-xl px-4 py-3 text-gray-900 placeholder-neutral-500 focus:outline-none focus:border-green-600 focus:ring-1 focus:ring-green-500 transition-all"
                      />
                    </div>
                    <div>
                      <input 
                        type="tel" 
                        value={customerPhone} 
                        onChange={e => setCustomerPhone(e.target.value)} 
                        placeholder="Phone Number"
                        className="w-full bg-white border border-gray-200 rounded-xl px-4 py-3 text-gray-900 placeholder-neutral-500 focus:outline-none focus:border-green-600 focus:ring-1 focus:ring-green-500 transition-all"
                      />
                    </div>
                    {checkoutError && (
                      <div className="text-red-400 text-sm bg-red-400/10 p-2 rounded-lg border border-red-500/20">
                        {checkoutError}
                      </div>
                    )}
                  </div>
                </div>

                <div className="flex justify-between items-center mb-1 text-gray-900 font-bold text-lg">
                  <span>Subtotal</span>
                  <span>{menu.currency} {subtotal.toFixed(2)}</span>
                </div>
                <p className="text-xs text-gray-500 mb-5">* Taxes & charges calculated at checkout</p>
                <button 
                  disabled={isPlacingOrder}
                  className="w-full py-4 bg-green-600 hover:bg-green-500 text-white font-bold text-lg rounded-2xl shadow-lg shadow-green-500/20 active:scale-[0.98] transition-all disabled:opacity-50 disabled:cursor-not-allowed flex items-center justify-center" 
                  onClick={handleCheckout}
                >
                  {isPlacingOrder ? (
                    <span className="flex items-center gap-2">
                      <span className="w-5 h-5 border-2 border-neutral-950/30 border-t-neutral-950 rounded-full animate-spin"></span>
                      Reserving...
                    </span>
                  ) : (
                    'Proceed to Checkout →'
                  )}
                </button>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Sticky Cart Bar */}
      {totalItems > 0 && !showCart && !selectedItemForModal && (
        <div className="fixed bottom-6 inset-x-0 flex justify-center px-4 z-40">
          <button 
            className="w-full max-w-sm flex items-center justify-between px-5 py-3.5 bg-white border border-gray-200 rounded-full shadow-2xl shadow-black/10 active:scale-95 transition-transform"
            onClick={() => setShowCart(true)}
          >
            <div className="flex items-center gap-3">
              <span className="flex items-center justify-center bg-green-600 text-white font-bold text-sm w-7 h-7 rounded-full">{totalItems}</span>
              <span className="text-gray-900 font-medium text-sm">View Cart</span>
            </div>
            <span className="font-bold text-green-600">{menu.currency} {subtotal.toFixed(2)}</span>
          </button>
        </div>
      )}

      {/* Add Modifier Modal */}
      {selectedItemForModal && (
        <div className="mp-cart-overlay fixed inset-0 bg-black/70 backdrop-blur-sm z-50 flex items-end sm:items-center justify-center" onClick={() => setSelectedItemForModal(null)}>
          <div className="mp-cart-drawer w-full max-w-md bg-white border border-gray-200 rounded-t-3xl sm:rounded-3xl p-6 shadow-2xl" onClick={e => e.stopPropagation()}>
            <div className="flex justify-between items-start mb-6">
              <div>
                <h3 className="text-xl font-bold text-gray-900 tracking-tight">Customize</h3>
                <p className="text-sm text-gray-500 mt-0.5">{selectedItemForModal.name}</p>
              </div>
              <button className="w-8 h-8 flex items-center justify-center rounded-full bg-gray-100 text-gray-500 hover:text-gray-900" onClick={() => setSelectedItemForModal(null)}>✕</button>
            </div>
            
            <div className="space-y-3 mb-8 max-h-[50vh] overflow-y-auto hide-scrollbar">
              {selectedItemForModal.modifiers?.map(mod => (
                <label key={mod.id} className="flex items-center justify-between p-4 rounded-2xl border border-gray-200 bg-gray-50 hover:bg-gray-100 cursor-pointer transition-colors group" onClick={(e) => { e.preventDefault(); toggleModifier(mod.id); }}>
                  <div className="flex items-center gap-4">
                    <div className={`w-5 h-5 rounded flex items-center justify-center border transition-colors ${selectedModifiers.has(mod.id) ? 'bg-green-600 border-green-600' : 'border-gray-300 group-hover:border-gray-400'}`}>
                      {selectedModifiers.has(mod.id) && <span className="text-white text-xs font-bold leading-none">✓</span>}
                    </div>
                    <span className="font-medium text-gray-900">{mod.name}</span>
                  </div>
                  <span className="text-sm font-bold text-green-600">+{menu.currency} {mod.price.toFixed(2)}</span>
                </label>
              ))}
            </div>

            <button 
              className="w-full py-4 bg-green-600 hover:bg-green-500 text-white font-bold text-lg rounded-2xl transition-colors shadow-lg shadow-green-500/20 active:scale-[0.98]"
              onClick={handleModalAddToCart}
            >
              Add to Order
            </button>
          </div>
        </div>
      )}

      {/* Reservation Confirmation Modal */}
      {showReservationConfirm && (
        <div className="mp-cart-overlay fixed inset-0 bg-black/70 backdrop-blur-sm z-50 flex items-center justify-center p-4" onClick={() => !isPlacingOrder && setShowReservationConfirm(false)}>
          <div className="bg-white rounded-3xl w-full max-w-sm overflow-hidden shadow-2xl transform transition-all" onClick={e => e.stopPropagation()}>
            <div className="p-6">
              <div className="w-12 h-12 rounded-full bg-amber-100 flex items-center justify-center text-amber-600 text-2xl mb-4">
                ⏳
              </div>
              <h3 className="text-xl font-bold text-gray-900 mb-2">Reserve your items?</h3>
              <p className="text-sm text-gray-600 mb-4 leading-relaxed">
                Your selected items will be temporarily reserved for <strong className="text-gray-900">5 minutes</strong> while you complete your payment.
              </p>
              <p className="text-sm text-gray-600 mb-6 leading-relaxed">
                If payment is not completed within 5 minutes, the reservation will expire automatically and the items will become available again.
              </p>
              
              <div className="flex gap-3">
                <button 
                  disabled={isPlacingOrder}
                  className="flex-1 py-3 bg-gray-100 hover:bg-gray-200 text-gray-900 font-bold rounded-xl transition-colors disabled:opacity-50"
                  onClick={() => setShowReservationConfirm(false)}
                >
                  Go Back
                </button>
                <button 
                  disabled={isPlacingOrder}
                  className="flex-1 py-3 bg-green-600 hover:bg-green-500 text-white font-bold rounded-xl shadow-md shadow-green-500/20 active:scale-[0.98] transition-all disabled:opacity-50 flex items-center justify-center"
                  onClick={executeReservation}
                >
                  {isPlacingOrder ? (
                    <span className="flex items-center gap-2">
                      <span className="w-4 h-4 border-2 border-white/30 border-t-white rounded-full animate-spin"></span>
                      Reserving...
                    </span>
                  ) : (
                    'Continue'
                  )}
                </button>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
