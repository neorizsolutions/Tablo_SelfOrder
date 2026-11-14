import React, { useState, useEffect } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import { adminApi } from '../../../services/api/adminApi';
import type { OrderResponse, PlatformOrderResponse } from '../../../services/api/adminApi';
import { useAuth } from '../../auth/hooks/useAuth';
import {
  ShoppingBag,
  RefreshCw,
  Search,
  Printer
} from 'lucide-react';
import { counterBillingApi, type CounterBillResponse } from '../../../services/api/counterBillingApi';

export const OrdersListPage: React.FC = () => {
  const { user } = useAuth();
  const [orders, setOrders] = useState<(OrderResponse | PlatformOrderResponse)[]>([]);
  const [loading, setLoading] = useState(true);
  const [filterStatus, setFilterStatus] = useState<string>('ALL');
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [error, setError] = useState<string | null>(null);
  const [viewingOrder, setViewingOrder] = useState<OrderResponse | PlatformOrderResponse | null>(null);
  const [receiptBill, setReceiptBill] = useState<CounterBillResponse | null>(null);
  const [printLoading, setPrintLoading] = useState(false);

  const handlePrintOrderReceipt = async (orderId: string) => {
    setPrintLoading(true);
    try {
      const res = await counterBillingApi.getBillById(orderId);
      if (res.succeeded && res.data) {
        setReceiptBill(res.data);
        setTimeout(() => {
          window.print();
        }, 150);
      } else {
        alert(res.message || 'Unable to load receipt for printing.');
      }
    } catch {
      alert('Failed to retrieve receipt details.');
    } finally {
      setPrintLoading(false);
    }
  };

  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const pageSize = 20;

  const formatDate = (dateString: string) => {
    return new Date(dateString).toLocaleString('en-GB', {
      day: '2-digit',
      month: 'short',
      year: 'numeric',
      hour: '2-digit',
      minute: '2-digit',
      hour12: true
    }).replace(',', ',');
  };

  const loadOrders = React.useCallback(async (currentPage: number = page) => {
    setLoading(true);
    setError(null);
    try {
      if (user?.role === 'PlatformAdmin') {
        const res = await adminApi.getPlatformOrders();
        if (res.succeeded && res.data) {
          const responseData = res.data as any;
          const itemsArray = Array.isArray(responseData)
            ? responseData
            : Array.isArray(responseData.items)
              ? responseData.items
              : Array.isArray(responseData.Items)
                ? responseData.Items
                : [];
          setOrders(itemsArray);
          setTotalPages(1);
        } else {
          setError(res.message ?? 'Failed to retrieve orders.');
        }
      } else {
        const res = await adminApi.getOrders(currentPage, pageSize);
        if (res.succeeded && res.data) {
          const responseData = res.data as any;
          const itemsArray = Array.isArray(responseData.items)
            ? responseData.items
            : Array.isArray(responseData.Items)
              ? responseData.Items
              : Array.isArray(responseData)
                ? responseData
                : [];
          setOrders(itemsArray);
          setTotalPages(responseData.totalPages ?? responseData.TotalPages ?? 1);
          setPage(currentPage);
        } else {
          setError(res.message ?? 'Failed to retrieve orders.');
        }
      }
    } catch (err) { console.error(err);
      setError('An error occurred while loading orders.');
    } finally {
      setLoading(false);
    }
  }, [page, user, pageSize]);

  useEffect(() => {
    loadOrders(1);
  }, [loadOrders]);

  const filteredOrders = (orders || []).filter(order => {
    const matchesStatus = filterStatus === 'ALL' || order.status === filterStatus;
    const matchesSearch =
      order.orderNumber.toLowerCase().includes(searchQuery.toLowerCase()) ||
      (order.customerName && order.customerName.toLowerCase().includes(searchQuery.toLowerCase())) ||
      (order.customerPhone && order.customerPhone.includes(searchQuery));
    return matchesStatus && matchesSearch;
  });

  return (
    <AppShell title="Live Orders Monitor">
      <div className="space-y-6 print:hidden">
        {/* Controls block */}
        <div className="bg-gray-50 p-4 border border-gray-200 rounded-2xl flex flex-col md:flex-row items-center justify-between gap-4 select-none">
          <div className="flex flex-wrap items-center gap-2 w-full md:w-auto">
            <button
              onClick={() => setFilterStatus('ALL')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'ALL'
                  ? 'bg-green-600 text-white shadow-md shadow-green-500/10'
                  : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'
              }`}
            >
              All Orders
            </button>
            <button
              onClick={() => setFilterStatus('PENDINGPAYMENT')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'PENDINGPAYMENT'
                  ? 'bg-sky-500 text-white shadow-md shadow-sky-500/10'
                  : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'
              }`}
            >
              Unpaid
            </button>
            <button
              onClick={() => setFilterStatus('PAID')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'PAID'
                  ? 'bg-emerald-500 text-white shadow-md shadow-emerald-500/10'
                  : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'
              }`}
            >
              Paid
            </button>
            <button
              onClick={() => setFilterStatus('CANCELLED')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'CANCELLED'
                  ? 'bg-rose-500 text-white shadow-md shadow-rose-500/10'
                  : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'
              }`}
            >
              Cancelled
            </button>
          </div>

          <div className="flex items-center gap-3 w-full md:w-auto">
            {/* Search Input */}
            <div className="relative flex-1 md:w-64">
              <Search className="w-4 h-4 text-gray-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                placeholder="Search orders, phone, customer..."
                value={searchQuery}
                onChange={e => setSearchQuery(e.target.value)}
                className="w-full pl-9 pr-4 py-1.5 bg-gray-50 text-xs text-gray-900 rounded-xl border border-gray-200 focus:outline-none focus:border-green-500"
              />
            </div>
            {/* Refresh */}
            <button
              onClick={() => loadOrders(page)}
              disabled={loading}
              className="p-2 bg-gray-50 hover:bg-gray-100 rounded-xl border border-gray-200 text-gray-500 hover:text-gray-900 cursor-pointer disabled:opacity-50"
            >
              <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
            </button>
          </div>
        </div>

        {error && (
          <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-4 rounded-xl text-sm">
            {error}
          </div>
        )}

        {/* Live Orders List Grid */}
        {loading ? (
          <div className="text-center py-12 text-gray-400 text-sm">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-green-600" />
            Loading live orders...
          </div>
        ) : filteredOrders.length === 0 ? (
          <div className="text-center py-16 bg-gray-50 border border-slate-900 rounded-2xl text-gray-400">
            <ShoppingBag className="w-10 h-10 mx-auto mb-2.5 text-slate-650" />
            <p className="font-semibold text-sm">No orders matching current filter.</p>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            {filteredOrders.map(order => (
              <div 
                key={order.id}
                onClick={() => user?.role === 'PlatformAdmin' ? setViewingOrder(order) : undefined}
                className={user?.role === 'PlatformAdmin' ? 'cursor-pointer' : ''}
              >
                <Card 
                  className={`transition-all bg-gray-50 backdrop-blur-md h-full ${user?.role === 'PlatformAdmin' ? 'hover:border-purple-500/50' : 'hover:border-gray-200'}`}
                >
                <CardHeader className="flex flex-row items-center justify-between border-b border-gray-200 pb-3">
                  <div>
                    <CardTitle className="text-base flex items-center gap-2">
                      Order #{order.orderNumber}
                      {user?.role === 'PlatformAdmin' && 'restaurantName' in order && (
                        <Badge variant="slate" size="sm" className="ml-2 bg-gray-100 text-gray-700 border-gray-300">
                          {order.restaurantName}
                        </Badge>
                      )}
                    </CardTitle>
                    <CardDescription>{formatDate(order.createdAtUtc)}</CardDescription>
                  </div>
                  <div className="flex flex-col items-end gap-1">
                    <Badge
                      variant={
                        order.status === 'PAID'
                          ? 'emerald'
                          : order.status === 'PENDINGPAYMENT'
                          ? 'sky'
                          : order.status === 'CANCELLED'
                          ? 'rose'
                          : 'amber'
                      }
                    >
                      {order.status === 'PAID' ? 'PAID' : order.status === 'PENDINGPAYMENT' ? 'UNPAID' : order.status}
                    </Badge>
                    <span className="text-[10px] text-gray-400 font-semibold">{order.paymentStatus}</span>
                  </div>
                </CardHeader>

                <CardContent className="py-4 space-y-4">
                  {/* Customer details banner */}
                  {(order.customerName || order.customerPhone) && (
                    <div className="p-3 bg-white/50 rounded-xl border border-gray-200 text-xs space-y-1">
                      {order.customerName && (
                        <div className="flex justify-between">
                          <span className="text-gray-400">Customer:</span>
                          <span className="font-semibold text-gray-700">{order.customerName}</span>
                        </div>
                      )}
                      {order.customerPhone && (
                        <div className="flex justify-between">
                          <span className="text-gray-400">Phone:</span>
                          <span className="font-semibold text-gray-700">{order.customerPhone}</span>
                        </div>
                      )}
                    </div>
                  )}

                  {/* Items Summary */}
                  <div>
                    <span className="text-[10px] text-gray-400 font-bold uppercase tracking-wider block mb-2">Order Items</span>
                    <div className="space-y-1.5">
                      {order.items.map(item => (
                        <div key={item.id} className="flex justify-between items-center text-xs">
                          <span className="text-gray-700 font-medium">{item.itemName}</span>
                          <span className="text-gray-500">×{item.quantity}</span>
                        </div>
                      ))}
                    </div>
                  </div>

                  {/* Totals */}
                    <div className="flex justify-between items-center pt-3 border-t border-gray-200 text-sm">
                      <span className="font-medium text-gray-500">Total Bill</span>
                      <span className="font-black text-gray-900">₹{order.total.toFixed(2)}</span>
                    </div>
                  </CardContent>
                </Card>
              </div>
            ))}
          </div>
        )}
        
        {/* Pagination Controls */}
        {!loading && totalPages > 1 && user?.role !== 'PlatformAdmin' && (
          <div className="flex justify-between items-center bg-gray-50 p-4 border border-gray-200 rounded-2xl">
            <button
              onClick={() => loadOrders(page - 1)}
              disabled={page === 1}
              className="px-4 py-2 bg-white text-gray-700 text-sm font-semibold rounded-xl border border-gray-200 hover:bg-gray-50 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              Previous
            </button>
            <span className="text-sm text-gray-500 font-medium">
              Page {page} of {totalPages}
            </span>
            <button
              onClick={() => loadOrders(page + 1)}
              disabled={page === totalPages}
              className="px-4 py-2 bg-white text-gray-700 text-sm font-semibold rounded-xl border border-gray-200 hover:bg-gray-50 disabled:opacity-50 disabled:cursor-not-allowed"
            >
              Next
            </button>
          </div>
        )}
      </div>

      {viewingOrder && (
        <div className="fixed inset-0 bg-gray-50/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
          <div className="bg-white border border-gray-200 rounded-2xl w-full max-w-2xl overflow-hidden relative shadow-2xl flex flex-col max-h-[90vh]">
            <div className="p-4 border-b border-gray-200 flex justify-between items-center bg-white/50">
              <div>
                <h3 className="text-lg font-bold text-gray-900 flex items-center gap-2">
                  Order #{viewingOrder.orderNumber}
                  {'restaurantName' in viewingOrder && (
                    <Badge variant="amber" size="sm">{viewingOrder.restaurantName}</Badge>
                  )}
                </h3>
                <p className="text-xs text-gray-500 mt-1">{formatDate(viewingOrder.createdAtUtc)}</p>
                {viewingOrder.fulfillmentType && <p className="text-sm text-gray-600">{({ DINEIN: "Dine in", PICKUP: "Takeaway", DELIVERY: "Delivery" } as Record<string, string>)[viewingOrder.fulfillmentType.toUpperCase()] ?? viewingOrder.fulfillmentType}</p>}
              </div>
              <button
                onClick={() => setViewingOrder(null)}
                className="text-gray-500 hover:text-gray-900 cursor-pointer p-2 hover:bg-gray-100 rounded-lg"
              >
                <RefreshCw className="w-5 h-5 hidden" /> {/* Just to keep spacing if needed */}
                ✕
              </button>
            </div>
            
            <div className="p-6 overflow-y-auto space-y-6">
              {/* Customer Info */}
              {(viewingOrder.customerName || viewingOrder.customerPhone) && (
                <div className="p-4 bg-gray-50 rounded-xl border border-gray-200 grid grid-cols-2 gap-4 text-sm">
                  {viewingOrder.customerName && (
                    <div>
                      <p className="text-gray-400 text-xs font-semibold mb-1">Customer</p>
                      <p className="text-gray-900">{viewingOrder.customerName}</p>
                    </div>
                  )}
                  {viewingOrder.customerPhone && (
                    <div>
                      <p className="text-gray-400 text-xs font-semibold mb-1">Phone</p>
                      <p className="text-gray-900">{viewingOrder.customerPhone}</p>
                    </div>
                  )}
                </div>
              )}

              {/* Items */}
              <div>
                <h4 className="text-sm font-bold text-gray-700 mb-3 uppercase tracking-wider">Items</h4>
                <div className="space-y-2">
                  {viewingOrder.items.map(item => (
                    <div key={item.id} className="flex justify-between items-center p-3 bg-gray-50/50 rounded-lg border border-gray-200 text-sm">
                      <div className="flex gap-3 items-center">
                        <span className="font-semibold text-gray-700">{item.quantity}x</span>
                        <span className="text-gray-900">{item.itemName}</span>
                      </div>
                      <div className="text-gray-700">₹{item.lineTotal.toFixed(2)}</div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Financials */}
              <div className="bg-gray-50 rounded-xl border border-gray-200 p-4 space-y-2 text-sm">
                <div className="flex justify-between text-gray-500">
                  <span>Subtotal</span>
                  <span>₹{viewingOrder.subtotal.toFixed(2)}</span>
                </div>
                {viewingOrder.discount > 0 && (
                  <div className="flex justify-between text-emerald-400">
                    <span>Discount</span>
                    <span>-₹{viewingOrder.discount.toFixed(2)}</span>
                  </div>
                )}
                {viewingOrder.tax > 0 && (
                  <div className="flex justify-between text-gray-500">
                    <span>Tax</span>
                    <span>₹{viewingOrder.tax.toFixed(2)}</span>
                  </div>
                )}
                {viewingOrder.serviceCharge > 0 && (
                  <div className="flex justify-between text-gray-500">
                    <span>Service Charge</span>
                    <span>₹{viewingOrder.serviceCharge.toFixed(2)}</span>
                  </div>
                )}
                <div className="pt-2 mt-2 border-t border-gray-200 flex justify-between items-center">
                  <span className="font-bold text-gray-900">Total</span>
                  <span className="font-black text-lg text-gray-900">₹{viewingOrder.total.toFixed(2)}</span>
                </div>
              </div>

              {/* Statuses */}
              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-gray-50 rounded-xl border border-gray-200">
                  <p className="text-gray-400 text-xs font-semibold mb-2">Payment Status</p>
                  <Badge variant={viewingOrder.status === 'PAID' ? 'emerald' : 'amber'}>
                    {viewingOrder.paymentStatus}
                  </Badge>
                </div>
                <div className="p-4 bg-gray-50 rounded-xl border border-gray-200">
                  <p className="text-gray-400 text-xs font-semibold mb-2">Bill Status</p>
                  <Badge variant={viewingOrder.billProcessed ? 'sky' : 'slate'}>
                    {viewingOrder.billProcessed ? 'Processed' : 'Not Processed'}
                  </Badge>
                  {viewingOrder.billProcessed && viewingOrder.billProcessedAtUtc && (
                    <p className="text-[10px] text-gray-400 mt-2">
                      {formatDate(viewingOrder.billProcessedAtUtc)}
                    </p>
                  )}
                </div>
              </div>

              {/* Receipt Reprint Action */}
              <button
                onClick={() => handlePrintOrderReceipt(viewingOrder.id)}
                disabled={printLoading}
                className="w-full flex items-center justify-center gap-2 py-2.5 px-4 bg-slate-900 hover:bg-slate-800 text-white rounded-xl text-xs font-bold transition shadow-sm cursor-pointer disabled:opacity-50"
              >
                <Printer className="w-4 h-4" />
                {printLoading ? 'Loading Receipt...' : 'Print Thermal Receipt (80mm)'}
              </button>

            </div>
          </div>
        </div>
      )}

      {/* ── THERMAL RECEIPT PRINT TEMPLATE (80mm width standard) ──────────── */}
      {receiptBill && (
        <div className="hidden print:block text-black bg-white p-2 font-mono text-xs w-[80mm] mx-auto leading-tight">
          <div className="text-center pb-2 border-b border-black border-dashed">
            <h2 className="text-base font-bold uppercase tracking-wider">
              {receiptBill.restaurantName}
            </h2>
            {receiptBill.restaurantAddress && (
              <p className="text-[10px] mt-0.5">
                {receiptBill.restaurantAddress}
              </p>
            )}
            {receiptBill.restaurantPhone && (
              <p className="text-[10px]">
                Tel: {receiptBill.restaurantPhone}
              </p>
            )}
            <p className="text-sm font-bold mt-1">RECEIPT REPRINT</p>
          </div>

          <div className="py-2 border-b border-black border-dashed space-y-0.5 text-[11px]">
            <div className="flex justify-between">
              <span>Bill No:</span>
              <span className="font-bold">{receiptBill.orderNumber}</span>
            </div>
            <div className="flex justify-between">
              <span>Date:</span>
              <span>
                {new Date(receiptBill.paidAtUtc).toLocaleString()}
              </span>
            </div>
            <div className="flex justify-between">
              <span>Staff:</span>
              <span>{receiptBill.cashierName || 'Staff'}</span>
            </div>
            {receiptBill.customerName && (
              <div className="flex justify-between">
                <span>Customer:</span>
                <span>{receiptBill.customerName}</span>
              </div>
            )}
            {receiptBill.customerPhone && (
              <div className="flex justify-between">
                <span>Phone:</span>
                <span>{receiptBill.customerPhone}</span>
              </div>
            )}
          </div>

          {/* Line Items */}
          <div className="py-2 border-b border-black border-dashed">
            <div className="flex justify-between font-bold text-[11px] pb-1 border-b border-black border-dotted mb-1">
              <span>Item</span>
              <span>Qty x Price</span>
              <span>Total</span>
            </div>
            {(receiptBill.items || []).map((item, idx) => (
              <div key={idx} className="mb-1 text-[11px]">
                <div className="flex justify-between font-semibold">
                  <span className="truncate max-w-[40mm]">
                    {item.itemName}
                  </span>
                  <span>
                    {item.quantity} x ₹{item.unitPrice.toFixed(2)}
                  </span>
                  <span>₹{item.lineTotal.toFixed(2)}</span>
                </div>
                {(item.modifiers || []).map((mod, mIdx) => (
                  <div key={mIdx} className="text-[9px] text-gray-700 pl-2 flex justify-between">
                    <span>+ {mod.name}</span>
                    <span>₹{mod.price.toFixed(2)}</span>
                  </div>
                ))}
              </div>
            ))}
          </div>

          {/* Pricing Totals */}
          <div className="py-2 border-b border-black border-dashed space-y-1 text-[11px]">
            <div className="flex justify-between">
              <span>Subtotal:</span>
              <span>₹{receiptBill.subtotal.toFixed(2)}</span>
            </div>
            {(receiptBill.tax ?? 0) > 0 && (
              <div className="flex justify-between">
                <span>Tax:</span>
                <span>₹{receiptBill.tax.toFixed(2)}</span>
              </div>
            )}
            {(receiptBill.serviceCharge ?? 0) > 0 && (
              <div className="flex justify-between">
                <span>Service Charge:</span>
                <span>
                  ₹{receiptBill.serviceCharge.toFixed(2)}
                </span>
              </div>
            )}
            <div className="flex justify-between text-sm font-bold pt-1 border-t border-black border-dotted">
              <span>TOTAL:</span>
              <span>₹{receiptBill.total.toFixed(2)}</span>
            </div>
            <div className="flex justify-between">
              <span>Amount Paid:</span>
              <span>
                ₹{receiptBill.amountTendered.toFixed(2)}
              </span>
            </div>
            {receiptBill.changeGiven > 0 && (
              <div className="flex justify-between font-bold text-xs">
                <span>Change Due:</span>
                <span>
                  ₹{receiptBill.changeGiven.toFixed(2)}
                </span>
              </div>
            )}
          </div>

          <div className="pt-3 text-center text-[10px]">
            <p>Thank you for visiting!</p>
            <p className="mt-0.5">Please visit us again.</p>
          </div>
        </div>
      )}
    </AppShell>
  );
};

