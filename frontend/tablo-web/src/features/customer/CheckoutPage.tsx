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
  amount: number;             // in paise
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
  | 'details'
  | 'placing'
  | 'paying'
  | 'verifying'
  | 'success'
  | 'cancelled'
  | 'expired'
  | 'error';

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

  const [pendingOrderId, setPendingOrderId] = useState<string | null>(null);
  const [pendingOrderToken, setPendingOrderToken] = useState<string | null>(null);
  const [reservationExpiry, setReservationExpiry] = useState<string | null>(null);
  const [timeLeft, setTimeLeft] = useState<number | null>(null);

  useEffect(() => {
    if (!qrToken) return;
    fetchPublicMenu(qrToken).then(res => {
      if (res.succeeded && res.data) setMenu(res.data);
      setLoading(false);
    });
  }, [qrToken]);

  useEffect(() => {
    if (!loading && items.length === 0 && state !== 'success') navigate(`/menu/${qrToken}`);
  }, [loading, items, qrToken, navigate, state]);

  useEffect(() => { loadRazorpayScript(); }, []);

  useEffect(() => {
    if (!reservationExpiry || state === 'success' || state === 'expired') return;
    
    const interval = setInterval(() => {
      const now = new Date().getTime();
      const expiryStr = reservationExpiry.endsWith('Z') ? reservationExpiry : reservationExpiry + 'Z';
      const expiry = new Date(expiryStr).getTime();
      const diff = expiry - now;
      
      if (diff <= 0) {
        setTimeLeft(0);
        setState('expired');
        clearInterval(interval);
      } else {
        setTimeLeft(Math.floor(diff / 1000));
      }
    }, 1000);
    
    return () => clearInterval(interval);
  }, [reservationExpiry, state]);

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
      key: intent.publicKey,
      amount: Math.round(intent.amount * 100),
      currency: intent.currency.toUpperCase(),
      name: menu?.restaurantName ?? 'Tablo',
      description: `Order Payment`,
      order_id: intent.razorpayOrderId,
      prefill: {
        name: customerName,
        contact: customerPhone,
      },
      theme: { color: '#f59e0b' },
      modal: {
        ondismiss: () => {
          setState('cancelled');
        },
      },
      handler: async (response: RazorpaySuccessResponse) => {
        setState('verifying');
        setError(null);

        const verifyRes = await verifyPayment(
          orderId,
          response.razorpay_order_id,
          response.razorpay_payment_id,
          response.razorpay_signature
        );

        if (verifyRes.succeeded && verifyRes.data?.isVerified) {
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

    if (pendingOrderId && pendingOrderToken) {
      if (timeLeft === 0) {
        setState('expired');
        return;
      }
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
    
    if (order.reservationExpiresAtUtc) {
      setReservationExpiry(order.reservationExpiresAtUtc);
    }

    await openRazorpayCheckout(order.orderId.toString(), order.publicOrderToken);
  }

  async function retryPayment() {
    if (timeLeft === 0) {
      setState('expired');
      return;
    }
    if (pendingOrderId && pendingOrderToken) {
      await openRazorpayCheckout(pendingOrderId, pendingOrderToken);
    } else {
      await handlePlaceAndPay();
    }
  }

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-neutral-950 text-neutral-400 gap-4">
        <div className="cp-spinner" />
        <p className="animate-pulse">Loading checkout…</p>
      </div>
    );
  }

  const currency = menu?.currency ?? '';
  const isTimeCritical = timeLeft !== null && timeLeft < 60 && timeLeft > 0;

  return (
    <div className="cp-root pt-6 px-4 pb-24 max-w-lg mx-auto">
      {/* Header */}
      <header className="flex items-center gap-4 mb-6">
        <button 
          className="w-10 h-10 flex items-center justify-center rounded-full bg-neutral-900 border border-neutral-800 text-neutral-400 hover:text-neutral-200 hover:bg-neutral-800 transition-colors"
          onClick={() => navigate(`/menu/${qrToken}`)}
        >
          ←
        </button>
        <div>
          <h1 className="text-2xl font-extrabold text-neutral-100 tracking-tight">Checkout</h1>
          {menu && (
            <p className="text-sm font-medium text-amber-500">
              {menu.restaurantName} {menu.tableNumber ? ` • Table ${menu.tableNumber}` : ''}
            </p>
          )}
        </div>
      </header>

      {/* Reservation Timer Banner */}
      {reservationExpiry && timeLeft !== null && timeLeft > 0 && state !== 'success' && state !== 'expired' && (
        <div className={`flex items-center gap-3 p-4 rounded-2xl mb-6 border transition-colors ${isTimeCritical ? 'bg-red-500/10 border-red-500/30 text-red-400' : 'bg-amber-500/10 border-amber-500/30 text-amber-500'}`}>
          <span className="text-xl animate-pulse">⏳</span>
          <div className="flex flex-col">
            <span className="text-xs font-bold uppercase tracking-wider mb-0.5">Items Reserved</span>
            <span className="text-sm font-medium text-neutral-300">
              Complete payment within <strong className={`font-bold ${isTimeCritical ? 'text-red-400' : 'text-amber-500'}`}>
                {Math.floor(timeLeft / 60).toString().padStart(2, '0')}:{(timeLeft % 60).toString().padStart(2, '0')}
              </strong>
            </span>
          </div>
        </div>
      )}

      {/* Main Content Form */}
      <div className="flex flex-col gap-5">
        
        {/* Order Summary */}
        <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-5 shadow-lg">
          <h2 className="text-sm font-bold text-neutral-500 uppercase tracking-wider mb-4">Your Items</h2>
          <div className="flex flex-col gap-4">
            {items.map(item => (
              <div key={item.cartItemId} className="flex flex-col gap-1">
                <div className="flex justify-between items-start">
                  <div className="flex gap-3">
                    <span className="font-bold text-neutral-400">{item.quantity}×</span>
                    <span className="font-semibold text-neutral-200">{item.name}</span>
                  </div>
                  <span className="font-bold text-neutral-100">{currency} {(item.price * item.quantity).toFixed(2)}</span>
                </div>
                {item.selectedModifiers && item.selectedModifiers.length > 0 && (
                  <div className="flex flex-wrap gap-1.5 pl-7 mt-1">
                    {item.selectedModifiers.map(m => (
                      <span key={m.id} className="text-[10px] font-medium text-neutral-400 bg-neutral-950 px-1.5 py-0.5 rounded border border-neutral-800">+{m.name}</span>
                    ))}
                  </div>
                )}
              </div>
            ))}
          </div>
          
          <div className="mt-5 pt-4 border-t border-neutral-800">
            <div className="flex justify-between items-center text-sm font-semibold text-neutral-400 mb-2">
              <span>Subtotal (est.)</span>
              <span>{currency} {subtotal.toFixed(2)}</span>
            </div>
            <div className="flex justify-between items-center text-sm font-semibold text-neutral-500 mb-4">
              <span>Taxes & Charges</span>
              <span>Calculated by server</span>
            </div>
            <p className="text-xs text-neutral-500 border-l-2 border-amber-500 pl-2 leading-relaxed">
              Final totals including taxes & service charges will be calculated on the server.
            </p>
          </div>
        </div>

        {/* Customer Details */}
        <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-5 shadow-lg">
          <h2 className="text-sm font-bold text-neutral-500 uppercase tracking-wider mb-4">Your Details</h2>
          <div className="flex flex-col gap-4">
            <div className="flex flex-col gap-1.5">
              <label htmlFor="customerName" className="text-xs font-bold text-neutral-400 ml-1">Name</label>
              <input
                id="customerName"
                type="text"
                className="w-full bg-neutral-950 border border-neutral-800 text-neutral-100 px-4 py-3 rounded-xl focus:outline-none focus:ring-2 focus:ring-amber-500/50 focus:border-amber-500 transition-shadow"
                placeholder="e.g. John Doe"
                value={customerName}
                onChange={e => setCustomerName(e.target.value)}
                disabled={state !== 'details' && state !== 'error' && state !== 'cancelled'}
                required
              />
            </div>
            <div className="flex flex-col gap-1.5">
              <label htmlFor="customerPhone" className="text-xs font-bold text-neutral-400 ml-1">Phone Number</label>
              <input
                id="customerPhone"
                type="tel"
                className="w-full bg-neutral-950 border border-neutral-800 text-neutral-100 px-4 py-3 rounded-xl focus:outline-none focus:ring-2 focus:ring-amber-500/50 focus:border-amber-500 transition-shadow"
                placeholder="e.g. +91 98765 43210"
                value={customerPhone}
                onChange={e => setCustomerPhone(e.target.value)}
                disabled={state !== 'details' && state !== 'error' && state !== 'cancelled'}
                required
              />
            </div>
          </div>
        </div>

        {/* Status Messaging */}
        {state === 'verifying' && (
          <div className="flex items-center gap-3 p-4 rounded-2xl bg-blue-500/10 border border-blue-500/30 text-blue-400 text-sm font-medium">
            <span className="cp-spinner-sm !border-blue-400 !border-t-transparent" /> Verifying payment securely…
          </div>
        )}

        {state === 'expired' && (
          <div className="cp-expiration-lock flex flex-col items-center gap-3 p-6 rounded-3xl bg-neutral-900 border-2 border-red-500/30 text-center shadow-2xl">
            <div className="w-12 h-12 rounded-full bg-red-500/10 flex items-center justify-center text-red-500 text-2xl mb-1">
              ⚠️
            </div>
            <h3 className="text-lg font-bold text-neutral-100">Reservation Expired</h3>
            <p className="text-sm text-neutral-400 mb-2">
              The 5-minute window has closed and your items have been released. Please return to the menu and re-add them.
            </p>
            <button 
              className="w-full py-3.5 bg-neutral-800 hover:bg-neutral-700 text-neutral-200 font-bold rounded-xl transition-colors"
              onClick={() => navigate(`/menu/${qrToken}`)}
            >
              Return to Menu
            </button>
          </div>
        )}

        {state === 'cancelled' && (
          <div className="flex items-start gap-3 p-4 rounded-2xl bg-neutral-900 border border-neutral-700 text-neutral-300 text-sm font-medium">
            <span className="text-lg leading-none mt-0.5">⚠️</span>
            <p>Payment was cancelled or closed. You can retry below — your order reservation is saved.</p>
          </div>
        )}

        {error && state !== 'expired' && (
          <div className="flex items-start gap-3 p-4 rounded-2xl bg-red-500/10 border border-red-500/30 text-red-400 text-sm font-medium">
            <span className="text-lg leading-none mt-0.5">⚠️</span>
            <p>{error}</p>
          </div>
        )}

        {/* Primary CTA Button */}
        {(state === 'details' || state === 'error' || state === 'placing') && (
          <button
            id="btn-place-order"
            className="w-full py-4 mt-2 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-400 hover:to-amber-500 text-neutral-950 font-extrabold text-lg rounded-2xl shadow-lg shadow-amber-500/20 active:scale-[0.98] transition-all disabled:opacity-50 disabled:scale-100 flex items-center justify-center gap-2"
            onClick={handlePlaceAndPay}
            disabled={state === 'placing'}
          >
            {state === 'placing' ? (
              <><span className="cp-spinner-sm !border-neutral-950 !border-t-transparent" /> Placing Order…</>
            ) : (
              <>Pay with Razorpay&nbsp;→</>
            )}
          </button>
        )}

        {/* Retry Button */}
        {state === 'cancelled' && (
          <button
            id="btn-retry-payment"
            className="w-full py-4 mt-2 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-400 hover:to-amber-500 text-neutral-950 font-extrabold text-lg rounded-2xl shadow-lg shadow-amber-500/20 active:scale-[0.98] transition-all flex items-center justify-center gap-2"
            onClick={retryPayment}
          >
            Retry Payment&nbsp;→
          </button>
        )}

        {/* Loading / Locked State Button */}
        {(state === 'paying' || state === 'verifying') && (
          <button className="w-full py-4 mt-2 bg-neutral-800 text-neutral-400 font-bold text-lg rounded-2xl flex items-center justify-center gap-2 cursor-not-allowed opacity-70" disabled>
            <span className="cp-spinner-sm" />{' '}
            {state === 'paying' ? 'Payment in Progress…' : 'Verifying…'}
          </button>
        )}

        <p className="text-center text-xs font-medium text-neutral-600 mt-4 leading-relaxed px-4">
          Payment is processed securely via Razorpay. Your card details never reach our servers.
        </p>
      </div>
    </div>
  );
}
