import { useState, useEffect, useCallback } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicOrder } from '../../services/api';
import type { PublicOrderResponse } from '../../services/api';
import './TrackOrderPage.css';

const STATUS_STEPS = ['PLACED', 'ACCEPTED', 'PREPARING', 'READY', 'SERVED'];

const STATUS_META: Record<string, { label: string; emoji: string; message: string }> = {
  PLACED:    { label: 'Order Placed',     emoji: '📋', message: 'Your order has been received!' },
  ACCEPTED:  { label: 'Accepted',         emoji: '✅', message: 'The kitchen has accepted your order.' },
  PREPARING: { label: 'Preparing',        emoji: '👨‍🍳', message: 'Your food is being prepared.' },
  READY:     { label: 'Ready',            emoji: '🔔', message: 'Your order is ready! Being brought to you.' },
  SERVED:    { label: 'Served',           emoji: '🍽️', message: 'Enjoy your meal!' },
  CANCELLED: { label: 'Cancelled',        emoji: '❌', message: 'This order has been cancelled.' },
};

const POLL_INTERVAL_MS = 10_000; // 10 seconds

export default function TrackOrderPage() {
  const { publicOrderToken } = useParams<{ publicOrderToken: string }>();
  const navigate = useNavigate();
  const [order, setOrder] = useState<PublicOrderResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [lastUpdated, setLastUpdated] = useState<Date | null>(null);

  const pollOrder = useCallback(async () => {
    if (!publicOrderToken) return;
    const res = await fetchPublicOrder(publicOrderToken);
    if (res.succeeded && res.data) {
      setOrder(res.data);
      setLastUpdated(new Date());
      setError(null);
    } else {
      setError(res.message ?? 'Order not found.');
    }
    setLoading(false);
  }, [publicOrderToken]);

  useEffect(() => {
    pollOrder();
    const interval = setInterval(pollOrder, POLL_INTERVAL_MS);
    return () => clearInterval(interval);
  }, [pollOrder]);

  if (loading) {
    return (
      <div className="tp-loading">
        <div className="tp-spinner" />
        <p>Fetching your order…</p>
      </div>
    );
  }

  if (error || !order) {
    return (
      <div className="tp-error">
        <div>⚠️</div>
        <h2>Order Not Found</h2>
        <p>{error}</p>
      </div>
    );
  }

  const isCancelled = order.status === 'CANCELLED';
  const isServed = order.status === 'SERVED';
  const isTerminal = isCancelled || isServed;
  const currentStep = STATUS_STEPS.indexOf(order.status);
  const meta = STATUS_META[order.status] ?? STATUS_META.PLACED;

  return (
    <div className="tp-root">
      {/* Header */}
      <header className="tp-header">
        <div className="tp-header-inner">
          <div>
            <p className="tp-restaurant">{order.restaurantName}</p>
            <h1 className="tp-order-num">{order.orderNumber}</h1>
            <p className="tp-table">Table {order.tableNumber}</p>
          </div>
          <div className={`tp-status-badge tp-status-${order.status.toLowerCase()}`}>
            <span>{meta.emoji}</span>
            <span>{meta.label}</span>
          </div>
        </div>
      </header>

      <div className="tp-body">
        {/* Status message */}
        <div className="tp-message-card">
          <p className="tp-message-text">{meta.message}</p>
          {!isTerminal && (
            <p className="tp-poll-note">
              Status updates automatically every {POLL_INTERVAL_MS / 1000}s
              {lastUpdated && ` · Last checked ${lastUpdated.toLocaleTimeString()}`}
            </p>
          )}
        </div>

        {/* Progress stepper */}
        {!isCancelled && (
          <div className="tp-stepper">
            {STATUS_STEPS.map((step, idx) => (
              <div
                key={step}
                className={`tp-step${idx < currentStep ? ' done' : ''}${idx === currentStep ? ' active' : ''}`}
              >
                <div className="tp-step-dot">
                  {idx < currentStep ? '✓' : idx === currentStep ? STATUS_META[step]?.emoji : ''}
                </div>
                <span className="tp-step-label">{STATUS_META[step]?.label}</span>
                {idx < STATUS_STEPS.length - 1 && <div className="tp-step-line" />}
              </div>
            ))}
          </div>
        )}

        {/* Items */}
        <div className="tp-card">
          <h2 className="tp-section-title">Items</h2>
          {order.items.map((item, idx) => (
            <div key={idx} className="tp-item-row">
              <div className="tp-item-left">
                <span className="tp-item-qty">{item.quantity}×</span>
                <span className="tp-item-name">{item.itemName}</span>
              </div>
              <span className="tp-item-price">{item.lineTotal.toFixed(2)}</span>
            </div>
          ))}
        </div>

        {/* Totals */}
        <div className="tp-card tp-totals">
          <div className="tp-total-row">
            <span>Subtotal</span>
            <span>{order.subtotal.toFixed(2)}</span>
          </div>
          {order.tax > 0 && (
            <div className="tp-total-row">
              <span>Tax</span>
              <span>{order.tax.toFixed(2)}</span>
            </div>
          )}
          {order.serviceCharge > 0 && (
            <div className="tp-total-row">
              <span>Service Charge</span>
              <span>{order.serviceCharge.toFixed(2)}</span>
            </div>
          )}
          {order.discount > 0 && (
            <div className="tp-total-row tp-discount">
              <span>Discount</span>
              <span>-{order.discount.toFixed(2)}</span>
            </div>
          )}
          <div className="tp-total-row tp-grand-total">
            <span>Total</span>
            <span>{order.total.toFixed(2)}</span>
          </div>
        </div>

        {/* CTA after served */}
        {isServed && (
          <div className="tp-served-banner">
            <p>🎉 Thank you for dining with us!</p>
          </div>
        )}

        {/* Back to menu */}
        {!isTerminal && (
          <button
            className="tp-back-btn"
            onClick={() => navigate(-1)}
          >
            ← Order More
          </button>
        )}
      </div>
    </div>
  );
}
