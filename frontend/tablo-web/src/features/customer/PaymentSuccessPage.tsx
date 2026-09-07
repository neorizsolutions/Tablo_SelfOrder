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
      <div className="psp-loading">
        <div className="psp-spinner" />
        <p>Loading your order…</p>
      </div>
    );
  }

  if (error || !order) {
    return (
      <div className="psp-error">
        <div className="psp-error-icon">⚠️</div>
        <h2>Could not load order</h2>
        <p>{error ?? 'Order not found.'}</p>
        <button className="psp-home-btn" onClick={() => navigate('/')}>
          Go Home
        </button>
      </div>
    );
  }

  const receiptUrl = publicOrderToken ? getReceiptUrl(publicOrderToken) : null;
  const paidAt = new Date(order.createdAtUtc);

  return (
    <div className="psp-root">
      {/* Success banner */}
      <div className="psp-hero">
        <div className="psp-check-circle">
          <span className="psp-check">✓</span>
        </div>
        <h1 className="psp-title">Payment Successful!</h1>
        <p className="psp-subtitle">Your order has been confirmed and paid.</p>
      </div>

      <div className="psp-body">
        {/* Order card */}
        <div className="psp-card">
          <div className="psp-card-header">
            <span className="psp-label">Restaurant</span>
            <span className="psp-value psp-restaurant">{order.restaurantName}</span>
          </div>

          <div className="psp-divider" />

          <div className="psp-row">
            <span className="psp-label">Order Number</span>
            <span className="psp-value psp-mono">{order.orderNumber}</span>
          </div>

          <div className="psp-row">
            <span className="psp-label">Status</span>
            <span className="psp-badge psp-badge-paid">✓ {order.status}</span>
          </div>

          {order.tableNumber && (
            <div className="psp-row">
              <span className="psp-label">Table</span>
              <span className="psp-value">{order.tableNumber}</span>
            </div>
          )}

          <div className="psp-row">
            <span className="psp-label">Date & Time</span>
            <span className="psp-value">
              {paidAt.toLocaleDateString()} at {paidAt.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
            </span>
          </div>
        </div>

        {/* Items */}
        <div className="psp-card">
          <h2 className="psp-section-title">Items Ordered</h2>
          {order.items.map((item, idx) => (
            <div key={idx} className="psp-item-row">
              <div className="psp-item-left">
                <span className="psp-item-qty">{item.quantity}×</span>
                <span className="psp-item-name">{item.itemName}</span>
              </div>
              <span className="psp-item-price">{order.subtotal > 0 ? '' : ''}{item.lineTotal.toFixed(2)}</span>
            </div>
          ))}
        </div>

        {/* Totals */}
        <div className="psp-card psp-totals-card">
          {order.subtotal > 0 && (
            <div className="psp-total-row">
              <span>Subtotal</span>
              <span>{order.subtotal.toFixed(2)}</span>
            </div>
          )}
          {order.tax > 0 && (
            <div className="psp-total-row">
              <span>Tax</span>
              <span>{order.tax.toFixed(2)}</span>
            </div>
          )}
          {order.serviceCharge > 0 && (
            <div className="psp-total-row">
              <span>Service Charge</span>
              <span>{order.serviceCharge.toFixed(2)}</span>
            </div>
          )}
          {order.discount > 0 && (
            <div className="psp-total-row psp-discount-row">
              <span>Discount</span>
              <span>-{order.discount.toFixed(2)}</span>
            </div>
          )}
          <div className="psp-divider" />
          <div className="psp-total-row psp-grand-total">
            <span>Total Paid</span>
            <span>{order.total.toFixed(2)}</span>
          </div>
        </div>

        {/* QR Code section */}
        <div className="psp-card psp-qr-section" style={{ display: 'flex', flexDirection: 'column', alignItems: 'center', gap: '1rem', padding: '2rem 1rem' }}>
          <h2 className="psp-section-title" style={{ border: 'none', marginBottom: 0 }}>Show this barcode at the counter</h2>
          <div style={{ background: 'white', padding: '1rem', borderRadius: '12px' }}>
            <QRCode value={publicOrderToken || ''} size={200} />
          </div>
          <p className="psp-mono" style={{ fontSize: '0.9rem', color: '#64748b' }}>{publicOrderToken}</p>
        </div>

        {/* Receipt actions */}
        {receiptUrl && (
          <div className="psp-receipt-section">
            <h2 className="psp-section-title">Your Receipt</h2>
            <div className="psp-receipt-buttons">
              <a
                id="btn-view-receipt"
                href={receiptUrl}
                target="_blank"
                rel="noreferrer"
                className="psp-btn psp-btn-primary"
              >
                <span>🧾</span> View Receipt
              </a>
              <a
                id="btn-download-receipt"
                href={receiptUrl}
                download={`Receipt_${order.orderNumber}.pdf`}
                className="psp-btn psp-btn-secondary"
              >
                <span>⬇️</span> Download PDF
              </a>
            </div>
            <p className="psp-receipt-note">
              A PDF receipt has been generated for your records.
            </p>
          </div>
        )}

        <div className="psp-footer-note">
          <p>Thank you for dining with us! 🎉</p>
          <p className="psp-token-note">Order reference: <span className="psp-mono">{publicOrderToken}</span></p>
        </div>
      </div>
    </div>
  );
}
