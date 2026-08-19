import { useState, useEffect, useRef } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicMenu } from '../../services/api';
import type { PublicMenuResponse, PublicMenuCategoryResponse } from '../../services/api';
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
    return items.find(i => i.id === id)?.quantity ?? 0;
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
            <p className="mp-table-tag">
              <span className="mp-table-icon">🪑</span> Table {menu.tableNumber}
            </p>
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
                          <button
                            className="mp-add-btn"
                            onClick={() => addItem({ id: item.id, name: item.name, price: item.price, image: item.image })}
                          >
                            + ADD
                          </button>
                        ) : (
                          <div className="mp-qty-control">
                            <button
                              className="mp-qty-btn"
                              onClick={() => removeItem(item.id)}
                            >−</button>
                            <span className="mp-qty-num">{qty}</span>
                            <button
                              className="mp-qty-btn"
                              onClick={() => addItem({ id: item.id, name: item.name, price: item.price, image: item.image })}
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
                  <div key={i.id} className="mp-cart-item">
                    <div className="mp-cart-item-info">
                      <span className="mp-cart-item-name">{i.name}</span>
                      <span className="mp-cart-item-price">{menu.currency} {(i.price * i.quantity).toFixed(2)}</span>
                    </div>
                    <div className="mp-qty-control mp-qty-sm">
                      <button className="mp-qty-btn" onClick={() => removeItem(i.id)}>−</button>
                      <span className="mp-qty-num">{i.quantity}</span>
                      <button className="mp-qty-btn" onClick={() => addItem({ id: i.id, name: i.name, price: i.price, image: i.image })}>+</button>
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
      {totalItems > 0 && (
        <button className="mp-cart-bar" onClick={() => setShowCart(true)}>
          <span className="mp-cart-bar-count">{totalItems} item{totalItems > 1 ? 's' : ''}</span>
          <span>View Cart</span>
          <span className="mp-cart-bar-price">{menu.currency} {subtotal.toFixed(2)}</span>
        </button>
      )}
    </div>
  );
}
