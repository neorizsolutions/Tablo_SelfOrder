import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import {
  fetchPublicMenu,
  fetchPublicOrder,
  createPaymentIntent,
  verifyPayment,
} from '../../services/api';
import type { PublicMenuResponse, PublicOrderResponse } from '../../services/api';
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
  const { qrToken, publicOrderToken } = useParams<{ qrToken: string, publicOrderToken: string }>();
  const navigate = useNavigate();
  const [menu, setMenu] = useState<PublicMenuResponse | null>(null);
  const [orderData, setOrderData] = useState<PublicOrderResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [state, setState] = useState<CheckoutState>('details');
  const [error, setError] = useState<string | null>(null);

  const [reservationExpiry, setReservationExpiry] = useState<string | null>(null);
  const [timeLeft, setTimeLeft] = useState<number | null>(null);

  useEffect(() => {
    if (!qrToken || !publicOrderToken) {
      navigate(`/menu/${qrToken}`);
      return;
    }
    Promise.all([
      fetchPublicMenu(qrToken),
      fetchPublicOrder(publicOrderToken)
    ]).then(([menuRes, orderRes]) => {
      if (menuRes.succeeded && menuRes.data) {
        setMenu(menuRes.data);
      }
      if (orderRes.succeeded && orderRes.data) {
        setOrderData(orderRes.data);
        if (orderRes.data.reservationExpiresAtUtc) {
          setReservationExpiry(orderRes.data.reservationExpiresAtUtc);
        }
      } else {
        navigate(`/menu/${qrToken}`);
      }
      setLoading(false);
    });
  }, [qrToken, publicOrderToken, navigate]);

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
        name: orderData?.customerName || '',
        contact: orderData?.customerPhone || '',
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
          // Clear cart manually since we don't have useCart here
          localStorage.removeItem('tablo_cart');
          localStorage.removeItem('tablo_cart_idempotency');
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
    if (!orderData?.orderId || !publicOrderToken) return;

    if (timeLeft === 0) {
      setState('expired');
      return;
    }

    setState('placing');
    setError(null);
    await openRazorpayCheckout(orderData.orderId.toString(), publicOrderToken);
  }

  async function retryPayment() {
    if (timeLeft === 0) {
      setState('expired');
      return;
    }
    if (orderData?.orderId && publicOrderToken) {
      await openRazorpayCheckout(orderData.orderId.toString(), publicOrderToken);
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
        <div className={`flex items-center gap-3 p-4 rounded-2xl mb-6 border transition-colors ${
          timeLeft <= 10 
            ? 'bg-red-600/20 border-red-500 text-red-400 animate-pulse' 
            : timeLeft <= 60 
              ? 'bg-red-500/10 border-red-500/30 text-red-400' 
              : 'bg-amber-500/10 border-amber-500/30 text-amber-500'
        }`}>
          <span className="text-xl animate-pulse">⏳</span>
          <div className="flex flex-col">
            <span className="text-xs font-bold uppercase tracking-wider mb-0.5">
              {timeLeft <= 60 ? 'Reservation expiring soon' : 'Items Reserved'}
            </span>
            <span className="text-sm font-medium text-neutral-300">
              {timeLeft <= 60 
                ? <>Your items will be released in <strong className={timeLeft <= 10 ? 'text-red-400 font-extrabold text-lg' : 'text-red-400 font-bold'}>{Math.floor(timeLeft / 60).toString().padStart(2, '0')}:{(timeLeft % 60).toString().padStart(2, '0')}</strong> if payment is not completed.</>
                : <span className="flex flex-col gap-0.5">
                    <span>Your selected items are reserved for <strong className="font-bold text-amber-500">{Math.floor(timeLeft / 60).toString().padStart(2, '0')}:{(timeLeft % 60).toString().padStart(2, '0')}</strong>.</span>
                    <span>Complete your payment before the timer expires.</span>
                  </span>
              }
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
            {orderData?.items.map((item, idx) => (
              <div key={idx} className="flex flex-col gap-1">
                <div className="flex justify-between items-start">
                  <div className="flex gap-3">
                    <span className="font-bold text-neutral-400">{item.quantity}×</span>
                    <span className="font-semibold text-neutral-200">{item.itemName}</span>
                  </div>
                  <span className="font-bold text-neutral-100">{currency} {item.lineTotal.toFixed(2)}</span>
                </div>
              </div>
            ))}
          </div>
          
          <div className="mt-5 pt-4 border-t border-neutral-800">
            <div className="flex justify-between items-center text-sm font-semibold text-neutral-400 mb-2">
              <span>Subtotal</span>
              <span>{currency} {orderData?.subtotal.toFixed(2)}</span>
            </div>
            {orderData?.tax ? (
              <div className="flex justify-between items-center text-sm font-semibold text-neutral-400 mb-2">
                <span>Tax</span>
                <span>{currency} {orderData.tax.toFixed(2)}</span>
              </div>
            ) : null}
            {orderData?.serviceCharge ? (
              <div className="flex justify-between items-center text-sm font-semibold text-neutral-400 mb-2">
                <span>Service Charge</span>
                <span>{currency} {orderData.serviceCharge.toFixed(2)}</span>
              </div>
            ) : null}
            <div className="flex justify-between items-center text-lg font-bold text-neutral-100 mt-4 pt-4 border-t border-neutral-800">
              <span>Total</span>
              <span>{currency} {orderData?.total.toFixed(2)}</span>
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
            <h3 className="text-xl font-bold text-neutral-100">Reservation Expired</h3>
            <p className="text-sm text-neutral-400 mb-4">
              Your reserved items have been released because payment was not completed within 5 minutes.
            </p>
            
            <div className="w-full bg-neutral-950 rounded-xl p-4 border border-neutral-800 mb-2">
              <div className="text-xs font-bold text-neutral-500 uppercase tracking-wider mb-2 text-left">Released Items:</div>
              <ul className="text-left space-y-1">
                {orderData?.items.map((item, i) => (
                  <li key={i} className="text-neutral-300 text-sm">
                    • {item.itemName} × {item.quantity}
                  </li>
                ))}
              </ul>
            </div>
            
            <p className="text-xs text-neutral-500 mb-4 italic">
              These items are now available to other customers.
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
