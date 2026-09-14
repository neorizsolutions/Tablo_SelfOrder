import { useState, useEffect, useRef } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicMenu } from '../../services/api';
import type { PublicMenuResponse, PublicMenuCategoryResponse, PublicMenuItemResponse } from '../../services/api';
import { useCart } from '../../hooks/useCart';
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

  const { items, addItem, removeItem, subtotal, totalItems } = useCart(qrToken);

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

  function scrollToCategory(id: string) {
    setActiveCategory(id);
    categoryRefs.current[id]?.scrollIntoView({ behavior: 'smooth', block: 'start' });
  }

  function getItemQty(id: string) {
    return items.filter(i => i.id === id).reduce((sum, i) => sum + i.quantity, 0);
  }

  function handleAddClick(item: PublicMenuItemResponse) {
    if (item.modifiers && item.modifiers.length > 0) {
      setSelectedItemForModal(item);
      setSelectedModifiers(new Set());
    } else {
      addItem({ id: item.id, name: item.name, basePrice: item.price, image: item.image, selectedModifiers: [] });
    }
  }

  function handleModalAddToCart() {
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

  function handleCheckout() {
    setShowCart(false);
    navigate(`/order/checkout/${qrToken}`);
  }

  if (loading) {
    return (
      <div className="mp-loading">
        <div className="mp-spinner" />
        <p>Loading menu…</p>
      </div>
    );
  }

  if (error || !menu) {
    return (
      <div className="mp-error">
        <div className="mp-error-icon">⚠️</div>
        <h2>Oops!</h2>
        <p>{error ?? 'Something went wrong.'}</p>
      </div>
    );
  }

  return (
    <div className="mp-root">
      {/* Header */}
      <header className="mp-header">
        <div className="mp-header-bg" />
        <div className="mp-header-content">
          {menu.restaurantLogo && (
            <img src={menu.restaurantLogo} alt="Logo" className="mp-logo" />
          )}
          <div>
            <h1 className="mp-restaurant-name">{menu.restaurantName}</h1>
            {menu.tableNumber && (
              <p className="mp-table-tag">
                <span className="mp-table-icon">🪑</span> Table {menu.tableNumber}
              </p>
            )}
          </div>
        </div>
      </header>

      {/* Category Nav */}
      <nav className="mp-cat-nav">
        {menu.categories.map(cat => (
          <button
            key={cat.id}
            className={`mp-cat-btn${activeCategory === cat.id ? ' active' : ''}`}
            onClick={() => scrollToCategory(cat.id)}
          >
            {cat.name}
          </button>
        ))}
      </nav>

      {/* Menu Items */}
      <main className="mp-main">
        {menu.categories.map((cat: PublicMenuCategoryResponse) => (
          <section
            key={cat.id}
            className="mp-category-section"
            ref={el => { categoryRefs.current[cat.id] = el; }}
          >
            <h2 className="mp-category-title">{cat.name}</h2>
            {cat.description && <p className="mp-category-desc">{cat.description}</p>}
            <div className="mp-items-grid">
              {cat.items.map(item => {
                const qty = getItemQty(item.id);
                return (
                  <div key={item.id} className="mp-item-card">
                    {item.image && (
                      <div className="mp-item-img-wrap">
                        <img src={item.image} alt={item.name} className="mp-item-img" />
                      </div>
                    )}
                    <div className="mp-item-body">
                      <div className="mp-item-info">
                        <h3 className="mp-item-name">{item.name}</h3>
                        {item.description && (
                          <p className="mp-item-desc">{item.description}</p>
                        )}
                        <p className="mp-item-price">
                          {menu.currency} {item.price.toFixed(2)}
                        </p>
                      </div>
                      <div className="mp-item-controls">
                        {qty === 0 ? (
                          item.stockTrackingEnabled && item.stockQuantity !== null && item.stockQuantity <= 0 ? (
                            <span className="mp-qty-num text-rose-500 font-bold px-3 py-1 bg-rose-500/10 rounded-lg">Sold Out</span>
                          ) : (
                            <button
                              className="mp-add-btn"
                              onClick={() => handleAddClick(item)}
                            >
                              + ADD
                            </button>
                          )
                        ) : (
                          <div className="mp-qty-control">
                            <span className="mp-qty-num text-amber-500 font-bold px-3 py-1 bg-amber-500/10 rounded-lg">{qty} added</span>
                            <button
                              className="mp-qty-btn bg-amber-500 text-slate-950 ml-2 disabled:opacity-50"
                              disabled={item.stockTrackingEnabled && item.stockQuantity !== null && qty >= item.stockQuantity}
                              onClick={() => handleAddClick(item)}
                            >+</button>
                          </div>
                        )}
                      </div>
                    </div>
                  </div>
                );
              })}
            </div>
          </section>
        ))}
      </main>

      {/* Cart Drawer */}
      {showCart && (
        <div className="mp-cart-overlay" onClick={() => setShowCart(false)}>
          <div className="mp-cart-drawer" onClick={e => e.stopPropagation()}>
            <div className="mp-cart-header">
              <h3>Your Order</h3>
              <button className="mp-cart-close" onClick={() => setShowCart(false)}>✕</button>
            </div>
            <div className="mp-cart-items">
              {items.length === 0 ? (
                <p className="mp-cart-empty">Your cart is empty</p>
              ) : (
                items.map(i => (
                  <div key={i.cartItemId} className="mp-cart-item flex-col items-start gap-2">
                    <div className="mp-cart-item-info w-full flex justify-between items-center">
                      <span className="mp-cart-item-name font-bold">{i.name}</span>
                      <span className="mp-cart-item-price text-amber-400">{menu.currency} {(i.price * i.quantity).toFixed(2)}</span>
                    </div>
                    {i.selectedModifiers.length > 0 && (
                      <div className="text-[10px] text-slate-400 flex flex-wrap gap-1">
                        {i.selectedModifiers.map(m => (
                          <span key={m.id} className="bg-slate-800 px-1.5 py-0.5 rounded">+{m.name}</span>
                        ))}
                      </div>
                    )}
                    <div className="mp-qty-control mp-qty-sm self-end">
                      <button className="mp-qty-btn" onClick={() => removeItem(i.cartItemId)}>−</button>
                      <span className="mp-qty-num">{i.quantity}</span>
                      <button 
                        className="mp-qty-btn disabled:opacity-50" 
                        disabled={(() => {
                          const itemDef = menu.categories.flatMap(c => c.items).find(x => x.id === i.id);
                          return itemDef?.stockTrackingEnabled && itemDef?.stockQuantity !== null && getItemQty(i.id) >= itemDef.stockQuantity;
                        })()}
                        onClick={() => addItem({ id: i.id, name: i.name, basePrice: i.basePrice, image: i.image, selectedModifiers: i.selectedModifiers })}
                      >
                        +
                      </button>
                    </div>
                  </div>
                ))
              )}
            </div>
            {items.length > 0 && (
              <div className="mp-cart-footer">
                <div className="mp-cart-subtotal">
                  <span>Subtotal</span>
                  <span>{menu.currency} {subtotal.toFixed(2)}</span>
                </div>
                <p className="mp-cart-tax-note">* Taxes & charges calculated at checkout</p>
                <button className="mp-checkout-btn" onClick={handleCheckout}>
                  Proceed to Checkout →
                </button>
              </div>
            )}
          </div>
        </div>
      )}

      {/* Sticky Cart Bar */}
      {totalItems > 0 && !showCart && !selectedItemForModal && (
        <button className="mp-cart-bar" onClick={() => setShowCart(true)}>
          <span className="mp-cart-bar-count">{totalItems} item{totalItems > 1 ? 's' : ''}</span>
          <span>View Cart</span>
          <span className="mp-cart-bar-price">{menu.currency} {subtotal.toFixed(2)}</span>
        </button>
      )}

      {/* Add Modifier Modal */}
      {selectedItemForModal && (
        <div className="mp-cart-overlay z-50" onClick={() => setSelectedItemForModal(null)}>
          <div className="bg-slate-900 border border-slate-800 rounded-t-3xl sm:rounded-3xl p-6 w-full max-w-md absolute bottom-0 sm:relative shadow-2xl animate-in slide-in-from-bottom" onClick={e => e.stopPropagation()}>
            <div className="flex justify-between items-center mb-4">
              <h3 className="text-lg font-bold text-slate-100">Customize {selectedItemForModal.name}</h3>
              <button className="text-slate-400 hover:text-slate-200 text-xl leading-none" onClick={() => setSelectedItemForModal(null)}>✕</button>
            </div>
            
            <div className="space-y-2 mb-6 max-h-[50vh] overflow-y-auto">
              {selectedItemForModal.modifiers?.map(mod => (
                <label key={mod.id} className="flex items-center justify-between p-3 rounded-xl border border-slate-800 bg-slate-950/50 hover:bg-slate-800 cursor-pointer transition-colors">
                  <div className="flex items-center gap-3">
                    <input 
                      type="checkbox" 
                      className="w-5 h-5 rounded accent-amber-500" 
                      checked={selectedModifiers.has(mod.id)}
                      onChange={() => toggleModifier(mod.id)}
                    />
                    <span className="text-sm text-slate-200">{mod.name}</span>
                  </div>
                  <span className="text-xs font-semibold text-amber-500">+{menu.currency} {mod.price.toFixed(2)}</span>
                </label>
              ))}
            </div>

            <button 
              className="w-full py-3.5 bg-amber-500 hover:bg-amber-600 text-slate-950 font-bold rounded-xl transition-colors shadow-lg shadow-amber-500/20"
              onClick={handleModalAddToCart}
            >
              Add to Order
            </button>
          </div>
        </div>
      )}
    </div>
  );
}
