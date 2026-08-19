import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicMenu, createPublicOrder } from '../../services/api';
import type { PublicMenuResponse } from '../../services/api';
import { useCart } from '../../hooks/useCart';
import './CheckoutPage.css';

export default function CheckoutPage() {
  const { qrToken } = useParams<{ qrToken: string }>();
  const navigate = useNavigate();
  const [menu, setMenu] = useState<PublicMenuResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [placing, setPlacing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const { items, clearCart, subtotal } = useCart(qrToken);

  useEffect(() => {
    if (!qrToken) return;
    fetchPublicMenu(qrToken).then(res => {
      if (res.succeeded && res.data) setMenu(res.data);
      setLoading(false);
    });
  }, [qrToken]);

  // If cart is empty, bounce back to menu
  useEffect(() => {
    if (!loading && items.length === 0) navigate(`/menu/${qrToken}`);
  }, [loading, items, qrToken, navigate]);

  async function placeOrder() {
    if (!qrToken || placing) return;
    setPlacing(true);
    setError(null);

    const res = await createPublicOrder(
      qrToken,
      items.map(i => ({ menuItemId: i.id, quantity: i.quantity }))
    );

    if (res.succeeded && res.data) {
      clearCart();
      navigate(`/order/track/${res.data.publicOrderToken}`);
    } else {
      setError(res.message ?? 'Failed to place order. Please try again.');
      setPlacing(false);
    }
  }

  if (loading) {
    return (
      <div className="cp-loading">
        <div className="cp-spinner" />
        <p>Loading…</p>
      </div>
    );
  }

  const currency = menu?.currency ?? '';

  // Estimate taxes (server is authoritative; this is display-only estimate)
  const TAX_NOTE = 'Final totals including taxes & service charges will be calculated on the server.';

  return (
    <div className="cp-root">
      <header className="cp-header">
        <button className="cp-back-btn" onClick={() => navigate(`/menu/${qrToken}`)}>
          ← Menu
        </button>
        <div>
          <h1 className="cp-title">Order Summary</h1>
          {menu && <p className="cp-subtitle">{menu.restaurantName} · Table {menu.tableNumber}</p>}
        </div>
      </header>

      <div className="cp-body">
        {/* Items list */}
        <div className="cp-card">
          <h2 className="cp-section-title">Your Items</h2>
          {items.map(item => (
            <div key={item.id} className="cp-line">
              <div className="cp-line-left">
                <span className="cp-line-qty">{item.quantity}×</span>
                <span className="cp-line-name">{item.name}</span>
              </div>
              <span className="cp-line-price">{currency} {(item.price * item.quantity).toFixed(2)}</span>
            </div>
          ))}
        </div>

        {/* Subtotal */}
        <div className="cp-card cp-totals">
          <div className="cp-total-row">
            <span>Subtotal</span>
            <span>{currency} {subtotal.toFixed(2)}</span>
          </div>
          <div className="cp-total-row cp-muted">
            <span>Taxes & Charges</span>
            <span>Calculated by server</span>
          </div>
          <p className="cp-note">{TAX_NOTE}</p>
        </div>

        {error && (
          <div className="cp-error-box">
            <span>⚠️</span> {error}
          </div>
        )}

        <button
          className="cp-place-btn"
          onClick={placeOrder}
          disabled={placing}
        >
          {placing ? (
            <><span className="cp-spinner-sm" /> Placing Order…</>
          ) : (
            <>Place Order &nbsp;→</>
          )}
        </button>

        <p className="cp-terms">
          By placing this order you agree to our service terms. Orders are final once placed.
        </p>
      </div>
    </div>
  );
}
