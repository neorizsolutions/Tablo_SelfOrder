import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { fetchPublicOrder, getReceiptUrl } from '../../services/api';
import type { PublicOrderResponse } from '../../services/api';
import QRCode from 'react-qr-code';
import './PaymentSuccessPage.css';

export default function PaymentSuccessPage() {
  const { publicOrderToken } = useParams<{ publicOrderToken: string }>();
  const navigate = useNavigate();
  const [order, setOrder] = useState<PublicOrderResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!publicOrderToken) return;
    fetchPublicOrder(publicOrderToken).then(res => {
      if (res.succeeded && res.data) {
        setOrder(res.data);
      } else {
        setError(res.message ?? 'Could not load order details.');
      }
      setLoading(false);
    });
  }, [publicOrderToken]);

  if (loading) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-neutral-950 text-neutral-400 gap-4">
        <div className="psp-spinner" />
        <p className="animate-pulse">Loading your order…</p>
      </div>
    );
  }

  if (error || !order) {
    return (
      <div className="flex flex-col items-center justify-center min-h-screen bg-neutral-950 text-neutral-400 gap-4 p-6 text-center">
        <div className="text-5xl mb-2">⚠️</div>
        <h2 className="text-2xl font-bold text-neutral-100 mb-1">Could not load order</h2>
        <p className="max-w-xs">{error ?? 'Order not found.'}</p>
        <button 
          className="mt-6 px-8 py-3 bg-neutral-800 hover:bg-neutral-700 text-neutral-100 font-bold rounded-xl transition-colors" 
          onClick={() => navigate('/')}
        >
          Go Home
        </button>
      </div>
    );
  }

  const receiptUrl = publicOrderToken ? getReceiptUrl(publicOrderToken) : null;
  const paidAt = new Date(order.createdAtUtc);

  return (
    <div className="psp-root pb-12">
      {/* Hero Section */}
      <div className="w-full bg-gradient-to-b from-green-900/40 to-neutral-950 pt-12 pb-8 px-6 text-center border-b border-neutral-800 shadow-sm">
        <div className="psp-check-circle w-20 h-20 mx-auto rounded-full bg-green-500/10 border-2 border-green-500 flex items-center justify-center mb-6">
          <span className="text-4xl text-green-500 font-bold leading-none">✓</span>
        </div>
        <h1 className="text-3xl font-extrabold text-neutral-50 tracking-tight mb-2">Payment Successful!</h1>
        <p className="text-neutral-400 font-medium">Your order has been confirmed and paid.</p>
      </div>

      <div className="w-full max-w-lg px-4 pt-8 flex flex-col gap-6">
        
        {/* QR Code Section (Hero element for the customer handoff) */}
        <div className="bg-gradient-to-b from-neutral-800 to-neutral-900 border border-neutral-700 rounded-3xl p-8 flex flex-col items-center gap-6 shadow-2xl relative overflow-hidden">
          <div className="absolute top-0 inset-x-0 h-1 bg-gradient-to-r from-amber-500 to-amber-600"></div>
          
          <div className="text-center">
            <h2 className="text-xl font-bold text-neutral-100 mb-1">Your Order Ticket</h2>
            <p className="text-sm text-neutral-400">Show this QR code at the counter</p>
          </div>
          
          <div className="bg-white p-4 rounded-2xl shadow-inner">
            <QRCode value={publicOrderToken || ''} size={220} level="M" />
          </div>
          
          <div className="bg-neutral-950/50 px-4 py-2 rounded-lg border border-neutral-800">
            <p className="font-mono text-sm text-amber-500 tracking-wider">{publicOrderToken}</p>
          </div>
        </div>

        {/* Order Details Card */}
        <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-6 shadow-lg flex flex-col gap-4">
          <div className="flex justify-between items-start gap-4">
            <span className="text-sm font-bold text-neutral-500 uppercase tracking-wider">Restaurant</span>
            <span className="text-base font-bold text-neutral-100 text-right">{order.restaurantName}</span>
          </div>
          
          <div className="h-px bg-neutral-800 w-full my-1"></div>

          <div className="flex justify-between items-center gap-4">
            <span className="text-sm font-semibold text-neutral-400">Order Number</span>
            <span className="font-mono text-sm font-bold text-neutral-200 bg-neutral-800 px-2 py-1 rounded">{order.orderNumber}</span>
          </div>

          <div className="flex justify-between items-center gap-4">
            <span className="text-sm font-semibold text-neutral-400">Status</span>
            <span className="text-xs font-bold uppercase tracking-wider text-green-400 bg-green-500/10 border border-green-500/20 px-2 py-1 rounded-full">
              ✓ {order.status}
            </span>
          </div>

          {order.tableNumber && (
            <div className="flex justify-between items-center gap-4">
              <span className="text-sm font-semibold text-neutral-400">Table</span>
              <span className="text-base font-bold text-neutral-200">{order.tableNumber}</span>
            </div>
          )}

          <div className="flex justify-between items-center gap-4">
            <span className="text-sm font-semibold text-neutral-400">Date & Time</span>
            <span className="text-sm font-medium text-neutral-300 text-right">
              {paidAt.toLocaleDateString()} at {paidAt.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
            </span>
          </div>
        </div>

        {/* Items Card */}
        <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-6 shadow-lg">
          <h2 className="text-sm font-bold text-neutral-500 uppercase tracking-wider mb-5">Items Ordered</h2>
          <div className="flex flex-col gap-4">
            {order.items.map((item, idx) => (
              <div key={idx} className="flex justify-between items-center gap-4">
                <div className="flex items-center gap-3">
                  <span className="font-bold text-neutral-400">{item.quantity}×</span>
                  <span className="font-semibold text-neutral-200">{item.itemName}</span>
                </div>
                <span className="font-bold text-neutral-300">{item.lineTotal.toFixed(2)}</span>
              </div>
            ))}
          </div>
        </div>

        {/* Totals Card */}
        <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-6 shadow-lg flex flex-col gap-3">
          {order.subtotal > 0 && (
            <div className="flex justify-between items-center text-sm font-medium text-neutral-400">
              <span>Subtotal</span>
              <span>{order.subtotal.toFixed(2)}</span>
            </div>
          )}
          {order.tax > 0 && (
            <div className="flex justify-between items-center text-sm font-medium text-neutral-400">
              <span>Tax</span>
              <span>{order.tax.toFixed(2)}</span>
            </div>
          )}
          {order.serviceCharge > 0 && (
            <div className="flex justify-between items-center text-sm font-medium text-neutral-400">
              <span>Service Charge</span>
              <span>{order.serviceCharge.toFixed(2)}</span>
            </div>
          )}
          {order.discount > 0 && (
            <div className="flex justify-between items-center text-sm font-bold text-green-400">
              <span>Discount</span>
              <span>-{order.discount.toFixed(2)}</span>
            </div>
          )}
          
          <div className="h-px bg-neutral-800 w-full my-2"></div>
          
          <div className="flex justify-between items-center">
            <span className="text-base font-bold text-neutral-200">Total Paid</span>
            <span className="text-xl font-extrabold text-amber-500">{order.total.toFixed(2)}</span>
          </div>
        </div>

        {/* Receipt Actions */}
        {receiptUrl && (
          <div className="bg-neutral-900 border border-neutral-800 rounded-3xl p-6 shadow-lg">
            <h2 className="text-sm font-bold text-neutral-500 uppercase tracking-wider mb-4">Your Receipt</h2>
            <div className="flex gap-3">
              <a
                id="btn-view-receipt"
                href={receiptUrl}
                target="_blank"
                rel="noreferrer"
                className="flex-1 flex items-center justify-center gap-2 py-3.5 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-400 hover:to-amber-500 text-neutral-950 font-bold rounded-xl shadow-lg shadow-amber-500/20 active:scale-[0.98] transition-all"
              >
                <span>🧾</span> View Receipt
              </a>
              <a
                id="btn-download-receipt"
                href={receiptUrl}
                download={`Receipt_${order.orderNumber}.pdf`}
                className="flex-1 flex items-center justify-center gap-2 py-3.5 bg-neutral-800 hover:bg-neutral-700 border border-neutral-700 text-neutral-200 font-bold rounded-xl active:scale-[0.98] transition-all"
              >
                <span>⬇️</span> Download PDF
              </a>
            </div>
            <p className="text-center text-xs text-neutral-500 mt-4">
              A PDF receipt has been generated for your records.
            </p>
          </div>
        )}

        <div className="text-center py-6 text-neutral-500 flex flex-col gap-2">
          <p className="text-sm font-medium">Thank you for dining with us! 🎉</p>
          <p className="text-xs">
            Order reference: <span className="font-mono bg-neutral-900 px-1.5 py-0.5 rounded border border-neutral-800">{publicOrderToken}</span>
          </p>
        </div>
      </div>
    </div>
  );
}
