import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
  fetchPublicMenu,
  createPublicOrder,
  createPaymentIntent,
  verifyPayment,
} from '../../services/api';
import type { PublicMenuResponse } from '../../services/api';
import { useCart } from '../../hooks/useCart';
import './CheckoutPage.css';

// Razorpay browser SDK types
declare global {
  interface Window {
    Razorpay: new (options: RazorpayOptions) => RazorpayInstance;
  }
}

interface RazorpayOptions {
  key: string;
  amount: number;             // in paise (smallest currency unit)
  currency: string;
  name: string;
  description?: string;
  order_id: string;           // Razorpay Order ID from backend
  prefill?: {
    name?: string;
    contact?: string;
  };
  theme?: { color?: string };
  modal?: {
    ondismiss?: () => void;
  };
  handler: (response: RazorpaySuccessResponse) => void;
}

interface RazorpaySuccessResponse {
  razorpay_payment_id: string;
  razorpay_order_id: string;
  razorpay_signature: string;
}

interface RazorpayInstance {
  open(): void;
  on(event: string, handler: () => void): void;
}

/** Dynamically loads the Razorpay checkout script if not already present. */
function loadRazorpayScript(): Promise<boolean> {
  return new Promise((resolve) => {
    if (window.Razorpay) { resolve(true); return; }
    const script = document.createElement('script');
    script.src = 'https://checkout.razorpay.com/v1/checkout.js';
    script.onload = () => resolve(true);
    script.onerror = () => resolve(false);
    document.body.appendChild(script);
  });
}

type CheckoutState =
  | 'details'       // Customer entering info
  | 'placing'       // Creating order on backend
  | 'paying'        // Razorpay checkout is open
  | 'verifying'     // Verifying payment on backend
  | 'success'       // Payment verified successfully
  | 'cancelled'     // Customer dismissed the payment modal
  | 'error';        // An error occurred

export default function CheckoutPage() {
  const { qrToken } = useParams<{ qrToken: string }>();
  const navigate = useNavigate();
  const [menu, setMenu] = useState<PublicMenuResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [state, setState] = useState<CheckoutState>('details');
  const [error, setError] = useState<string | null>(null);
  const { items, clearCart, subtotal } = useCart(qrToken);

  const [customerName, setCustomerName] = useState('');
  const [customerPhone, setCustomerPhone] = useState('');

  // Track the created order so that if payment is cancelled, we don't recreate
  const [pendingOrderId, setPendingOrderId] = useState<string | null>(null);
  const [pendingOrderToken, setPendingOrderToken] = useState<string | null>(null);

  useEffect(() => {
    if (!qrToken) return;
    fetchPublicMenu(qrToken).then(res => {
      if (res.succeeded && res.data) setMenu(res.data);
      setLoading(false);
    });
  }, [qrToken]);

  // If cart is empty, bounce back to menu
  useEffect(() => {
    if (!loading && items.length === 0 && state !== 'success') navigate(`/menu/${qrToken}`);
  }, [loading, items, qrToken, navigate, state]);

  // Pre-load the Razorpay script in the background
  useEffect(() => { loadRazorpayScript(); }, []);

  async function openRazorpayCheckout(orderId: string, orderToken: string) {
    setState('paying');
    setError(null);

    const intentRes = await createPaymentIntent(orderId, 'Razorpay');
    if (!intentRes.succeeded || !intentRes.data) {
      setError(intentRes.message ?? 'Failed to create payment. Please try again.');
      setState('error');
      return;
    }

    const intent = intentRes.data;

    if (!intent.publicKey) {
      setError('Payment gateway is not configured for this restaurant. Please contact support.');
      setState('error');
      return;
    }

    const loaded = await loadRazorpayScript();
    if (!loaded) {
      setError('Could not load payment gateway. Please check your internet connection and try again.');
      setState('error');
      return;
    }

    const options: RazorpayOptions = {
      key: intent.publicKey,                      // Razorpay Key ID — publishable, safe for browser
      amount: Math.round(intent.amount * 100),    // Convert to paise
      currency: intent.currency.toUpperCase(),
      name: menu?.restaurantName ?? 'Tablo',
      description: `Order Payment`,
      order_id: intent.razorpayOrderId,           // Razorpay Order ID from backend
      prefill: {
        name: customerName,
        contact: customerPhone,
      },
      theme: { color: '#f59e0b' },
      modal: {
        ondismiss: () => {
          // Payment was cancelled — allow retry without recreating the order
          setState('cancelled');
        },
      },
      handler: async (response: RazorpaySuccessResponse) => {
        // Payment completed in Razorpay checkout — NOW verify server-side
        setState('verifying');
        setError(null);

        const verifyRes = await verifyPayment(
          orderId,
          response.razorpay_order_id,
          response.razorpay_payment_id,
          response.razorpay_signature
        );

        if (verifyRes.succeeded && verifyRes.data?.isVerified) {
          // Payment verified — clear cart and navigate to success page
          setState('success');
          clearCart();
          navigate(`/order/success/${orderToken}`);
        } else {
          setError(verifyRes.message ?? 'Payment verification failed. Please contact support with your payment reference.');
          setState('error');
        }
      },
    };

    const rzp = new window.Razorpay(options);
    rzp.open();
  }

  async function handlePlaceAndPay() {
    if (!customerName.trim() || !customerPhone.trim()) {
      setError('Please provide your name and phone number to complete the order.');
      return;
    }
    if (!qrToken || state === 'placing') return;

    setState('placing');
    setError(null);

    // If we already created an order (user hit cancel previously), reuse it
    if (pendingOrderId && pendingOrderToken) {
      await openRazorpayCheckout(pendingOrderId, pendingOrderToken);
      return;
    }

    const res = await createPublicOrder(
      qrToken,
      items.map(i => ({ 
        menuItemId: i.id, 
        quantity: i.quantity,
        modifierIds: i.selectedModifiers?.map(m => m.id) || [] 
      })),
      customerName,
      customerPhone
    );

    if (!res.succeeded || !res.data) {
      setError(res.message ?? 'Failed to place order. Please try again.');
      setState('error');
      return;
    }

    const order = res.data;
    if (!order.orderId) {
      setError('Order was created but internal ID was missing. Please try again.');
      setState('error');
      return;
    }

    setPendingOrderId(order.orderId.toString());
    setPendingOrderToken(order.publicOrderToken);

    await openRazorpayCheckout(order.orderId.toString(), order.publicOrderToken);
  }

  async function retryPayment() {
    if (pendingOrderId && pendingOrderToken) {
      await openRazorpayCheckout(pendingOrderId, pendingOrderToken);
    } else {
      await handlePlaceAndPay();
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

  const TAX_NOTE = 'Final totals including taxes & service charges will be calculated on the server.';

  return (
    <div className="cp-root">
      <header className="cp-header">
        <button className="cp-back-btn" onClick={() => navigate(`/menu/${qrToken}`)}>
          ← Menu
        </button>
        <div>
          <h1 className="cp-title">Order Summary</h1>
          {menu && (
            <p className="cp-subtitle">
              {menu.restaurantName}
              {menu.tableNumber ? ` · Table ${menu.tableNumber}` : ''}
            </p>
          )}
        </div>
      </header>

      <div className="cp-body">
        {/* Items list */}
        <div className="cp-card">
          <h2 className="cp-section-title">Your Items</h2>
          {items.map(item => (
            <div key={item.cartItemId} className="cp-line" style={{ display: 'flex', flexDirection: 'column', alignItems: 'stretch' }}>
              <div style={{ display: 'flex', justifyContent: 'space-between', width: '100%' }}>
                <div className="cp-line-left">
                  <span className="cp-line-qty">{item.quantity}×</span>
                  <span className="cp-line-name">{item.name}</span>
                </div>
                <span className="cp-line-price">{currency} {(item.price * item.quantity).toFixed(2)}</span>
              </div>
              {item.selectedModifiers && item.selectedModifiers.length > 0 && (
                <div style={{ fontSize: '0.65rem', color: '#94a3b8', paddingLeft: '2rem', display: 'flex', flexWrap: 'wrap', gap: '4px', marginTop: '4px' }}>
                  {item.selectedModifiers.map(m => (
                    <span key={m.id} style={{ backgroundColor: '#1e293b', padding: '2px 6px', borderRadius: '4px' }}>+{m.name}</span>
                  ))}
                </div>
              )}
            </div>
          ))}
        </div>

        {/* Customer Details */}
        <div className="cp-card cp-details-card">
          <h2 className="cp-section-title">Your Details</h2>
          <div className="cp-input-group">
            <label htmlFor="customerName" className="cp-label">Name</label>
            <input
              id="customerName"
              type="text"
              className="cp-input"
              placeholder="e.g. John Doe"
              value={customerName}
              onChange={e => setCustomerName(e.target.value)}
              disabled={state !== 'details' && state !== 'error' && state !== 'cancelled'}
              required
            />
          </div>
          <div className="cp-input-group" style={{ marginTop: '1rem' }}>
            <label htmlFor="customerPhone" className="cp-label">Phone Number</label>
            <input
              id="customerPhone"
              type="tel"
              className="cp-input"
              placeholder="e.g. +91 98765 43210"
              value={customerPhone}
              onChange={e => setCustomerPhone(e.target.value)}
              disabled={state !== 'details' && state !== 'error' && state !== 'cancelled'}
              required
            />
          </div>
        </div>

        {/* Subtotal */}
        <div className="cp-card cp-totals">
          <div className="cp-total-row">
            <span>Subtotal (est.)</span>
            <span>{currency} {subtotal.toFixed(2)}</span>
          </div>
          <div className="cp-total-row cp-muted">
            <span>Taxes & Charges</span>
            <span>Calculated by server</span>
          </div>
          <p className="cp-note">{TAX_NOTE}</p>
        </div>

        {/* Status messages */}
        {state === 'verifying' && (
          <div className="cp-info-box">
            <span className="cp-spinner-sm" /> Verifying payment…
          </div>
        )}

        {state === 'cancelled' && (
          <div className="cp-warning-box">
            <span>⚠️</span> Payment was cancelled. You can retry below — your order is saved.
          </div>
        )}

        {error && (
          <div className="cp-error-box">
            <span>⚠️</span> {error}
          </div>
        )}

        {/* Primary CTA */}
        {(state === 'details' || state === 'error' || state === 'placing') && (
          <button
            id="btn-place-order"
            className="cp-place-btn"
            onClick={handlePlaceAndPay}
            disabled={state === 'placing'}
          >
            {state === 'placing' ? (
              <><span className="cp-spinner-sm" /> Placing Order…</>
            ) : (
              <>Pay with Razorpay&nbsp;→</>
            )}
          </button>
        )}

        {/* Retry button after cancellation */}
        {state === 'cancelled' && (
          <button
            id="btn-retry-payment"
            className="cp-place-btn"
            onClick={retryPayment}
          >
            Retry Payment&nbsp;→
          </button>
        )}

        {/* Loading states */}
        {(state === 'paying' || state === 'verifying') && (
          <button className="cp-place-btn" disabled>
            <span className="cp-spinner-sm" />{' '}
            {state === 'paying' ? 'Payment in Progress…' : 'Verifying…'}
          </button>
        )}

        <p className="cp-terms">
          Payment is processed securely via Razorpay. Your card details never reach our servers.
        </p>
      </div>
    </div>
  );
}
