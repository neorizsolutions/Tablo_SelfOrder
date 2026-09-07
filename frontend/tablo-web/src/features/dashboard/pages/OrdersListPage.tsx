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
  Search
} from 'lucide-react';

export const OrdersListPage: React.FC = () => {
  const { user } = useAuth();
  const [orders, setOrders] = useState<(OrderResponse | PlatformOrderResponse)[]>([]);
  const [loading, setLoading] = useState(true);
  const [filterStatus, setFilterStatus] = useState<string>('ALL');
  const [searchQuery, setSearchQuery] = useState<string>('');
  const [error, setError] = useState<string | null>(null);
  const [viewingOrder, setViewingOrder] = useState<OrderResponse | PlatformOrderResponse | null>(null);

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

  const loadOrders = async () => {
    setLoading(true);
    setError(null);
    try {
      let res;
      if (user?.role === 'PlatformAdmin') {
        res = await adminApi.getPlatformOrders();
      } else {
        res = await adminApi.getOrders();
      }
      
      if (res.succeeded && res.data) {
        setOrders(res.data);
      } else {
        setError(res.message ?? 'Failed to retrieve orders.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred while loading orders.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadOrders();
  }, []);

  const filteredOrders = orders.filter(order => {
    const matchesStatus = filterStatus === 'ALL' || order.status === filterStatus;
    const matchesSearch =
      order.orderNumber.toLowerCase().includes(searchQuery.toLowerCase()) ||
      (order.customerName && order.customerName.toLowerCase().includes(searchQuery.toLowerCase())) ||
      (order.customerPhone && order.customerPhone.includes(searchQuery));
    return matchesStatus && matchesSearch;
  });

  return (
    <AppShell title="Live Orders Monitor">
      <div className="space-y-6">
        {/* Controls block */}
        <div className="bg-slate-900/60 p-4 border border-slate-800 rounded-2xl flex flex-col md:flex-row items-center justify-between gap-4 select-none">
          <div className="flex flex-wrap items-center gap-2 w-full md:w-auto">
            <button
              onClick={() => setFilterStatus('ALL')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'ALL'
                  ? 'bg-amber-500 text-slate-950 shadow-md shadow-amber-500/10'
                  : 'bg-slate-950/60 text-slate-400 hover:text-slate-200 border border-slate-800'
              }`}
            >
              All Orders
            </button>
            <button
              onClick={() => setFilterStatus('PENDINGPAYMENT')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'PENDINGPAYMENT'
                  ? 'bg-sky-500 text-slate-950 shadow-md shadow-sky-500/10'
                  : 'bg-slate-950/60 text-slate-400 hover:text-slate-200 border border-slate-800'
              }`}
            >
              Unpaid
            </button>
            <button
              onClick={() => setFilterStatus('PAID')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'PAID'
                  ? 'bg-emerald-500 text-slate-950 shadow-md shadow-emerald-500/10'
                  : 'bg-slate-950/60 text-slate-400 hover:text-slate-200 border border-slate-800'
              }`}
            >
              Paid
            </button>
            <button
              onClick={() => setFilterStatus('CANCELLED')}
              className={`px-3 py-1.5 rounded-lg text-xs font-semibold transition-all ${
                filterStatus === 'CANCELLED'
                  ? 'bg-rose-500 text-slate-950 shadow-md shadow-rose-500/10'
                  : 'bg-slate-950/60 text-slate-400 hover:text-slate-200 border border-slate-800'
              }`}
            >
              Cancelled
            </button>
          </div>

          <div className="flex items-center gap-3 w-full md:w-auto">
            {/* Search Input */}
            <div className="relative flex-1 md:w-64">
              <Search className="w-4 h-4 text-slate-500 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                placeholder="Search orders, phone, customer..."
                value={searchQuery}
                onChange={e => setSearchQuery(e.target.value)}
                className="w-full pl-9 pr-4 py-1.5 bg-slate-950/60 text-xs text-slate-200 rounded-xl border border-slate-800 focus:outline-none focus:border-amber-500"
              />
            </div>
            {/* Refresh */}
            <button
              onClick={loadOrders}
              disabled={loading}
              className="p-2 bg-slate-950/60 hover:bg-slate-850 rounded-xl border border-slate-800 text-slate-400 hover:text-slate-200 cursor-pointer disabled:opacity-50"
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
          <div className="text-center py-12 text-slate-500 text-sm">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-amber-500" />
            Loading live orders...
          </div>
        ) : filteredOrders.length === 0 ? (
          <div className="text-center py-16 bg-slate-900/20 border border-slate-900 rounded-2xl text-slate-500">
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
                  className={`transition-all bg-slate-950/40 backdrop-blur-md h-full ${user?.role === 'PlatformAdmin' ? 'hover:border-purple-500/50' : 'hover:border-slate-800'}`}
                >
                <CardHeader className="flex flex-row items-center justify-between border-b border-slate-800/80 pb-3">
                  <div>
                    <CardTitle className="text-base flex items-center gap-2">
                      Order #{order.orderNumber}
                      {user?.role === 'PlatformAdmin' && 'restaurantName' in order && (
                        <Badge variant="slate" size="sm" className="ml-2 bg-slate-800 text-slate-300 border-slate-700">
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
                    <span className="text-[10px] text-slate-500 font-semibold">{order.paymentStatus}</span>
                  </div>
                </CardHeader>

                <CardContent className="py-4 space-y-4">
                  {/* Customer details banner */}
                  {(order.customerName || order.customerPhone) && (
                    <div className="p-3 bg-slate-900/50 rounded-xl border border-slate-800/80 text-xs space-y-1">
                      {order.customerName && (
                        <div className="flex justify-between">
                          <span className="text-slate-500">Customer:</span>
                          <span className="font-semibold text-slate-300">{order.customerName}</span>
                        </div>
                      )}
                      {order.customerPhone && (
                        <div className="flex justify-between">
                          <span className="text-slate-500">Phone:</span>
                          <span className="font-semibold text-slate-300">{order.customerPhone}</span>
                        </div>
                      )}
                    </div>
                  )}

                  {/* Items Summary */}
                  <div>
                    <span className="text-[10px] text-slate-500 font-bold uppercase tracking-wider block mb-2">Order Items</span>
                    <div className="space-y-1.5">
                      {order.items.map(item => (
                        <div key={item.id} className="flex justify-between items-center text-xs">
                          <span className="text-slate-300 font-medium">{item.itemName}</span>
                          <span className="text-slate-400">×{item.quantity}</span>
                        </div>
                      ))}
                    </div>
                  </div>

                  {/* Totals */}
                    <div className="flex justify-between items-center pt-3 border-t border-slate-800/80 text-sm">
                      <span className="font-medium text-slate-400">Total Bill</span>
                      <span className="font-black text-slate-100">₹{order.total.toFixed(2)}</span>
                    </div>
                  </CardContent>
                </Card>
              </div>
            ))}
          </div>
        )}
      </div>

      {viewingOrder && (
        <div className="fixed inset-0 bg-slate-950/80 backdrop-blur-sm flex items-center justify-center z-50 p-4 select-none">
          <div className="bg-slate-900 border border-slate-800 rounded-2xl w-full max-w-2xl overflow-hidden relative shadow-2xl flex flex-col max-h-[90vh]">
            <div className="p-4 border-b border-slate-800 flex justify-between items-center bg-slate-900/50">
              <div>
                <h3 className="text-lg font-bold text-slate-100 flex items-center gap-2">
                  Order #{viewingOrder.orderNumber}
                  {'restaurantName' in viewingOrder && (
                    <Badge variant="amber" size="sm">{viewingOrder.restaurantName}</Badge>
                  )}
                </h3>
                <p className="text-xs text-slate-400 mt-1">{formatDate(viewingOrder.createdAtUtc)}</p>
              </div>
              <button
                onClick={() => setViewingOrder(null)}
                className="text-slate-400 hover:text-slate-200 cursor-pointer p-2 hover:bg-slate-800 rounded-lg"
              >
                <RefreshCw className="w-5 h-5 hidden" /> {/* Just to keep spacing if needed */}
                ✕
              </button>
            </div>
            
            <div className="p-6 overflow-y-auto space-y-6">
              {/* Customer Info */}
              {(viewingOrder.customerName || viewingOrder.customerPhone) && (
                <div className="p-4 bg-slate-950 rounded-xl border border-slate-800/80 grid grid-cols-2 gap-4 text-sm">
                  {viewingOrder.customerName && (
                    <div>
                      <p className="text-slate-500 text-xs font-semibold mb-1">Customer</p>
                      <p className="text-slate-200">{viewingOrder.customerName}</p>
                    </div>
                  )}
                  {viewingOrder.customerPhone && (
                    <div>
                      <p className="text-slate-500 text-xs font-semibold mb-1">Phone</p>
                      <p className="text-slate-200">{viewingOrder.customerPhone}</p>
                    </div>
                  )}
                </div>
              )}

              {/* Items */}
              <div>
                <h4 className="text-sm font-bold text-slate-300 mb-3 uppercase tracking-wider">Items</h4>
                <div className="space-y-2">
                  {viewingOrder.items.map(item => (
                    <div key={item.id} className="flex justify-between items-center p-3 bg-slate-950/50 rounded-lg border border-slate-800 text-sm">
                      <div className="flex gap-3 items-center">
                        <span className="font-semibold text-slate-300">{item.quantity}x</span>
                        <span className="text-slate-200">{item.itemName}</span>
                      </div>
                      <div className="text-slate-300">₹{item.lineTotal.toFixed(2)}</div>
                    </div>
                  ))}
                </div>
              </div>

              {/* Financials */}
              <div className="bg-slate-950 rounded-xl border border-slate-800 p-4 space-y-2 text-sm">
                <div className="flex justify-between text-slate-400">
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
                  <div className="flex justify-between text-slate-400">
                    <span>Tax</span>
                    <span>₹{viewingOrder.tax.toFixed(2)}</span>
                  </div>
                )}
                {viewingOrder.serviceCharge > 0 && (
                  <div className="flex justify-between text-slate-400">
                    <span>Service Charge</span>
                    <span>₹{viewingOrder.serviceCharge.toFixed(2)}</span>
                  </div>
                )}
                <div className="pt-2 mt-2 border-t border-slate-800 flex justify-between items-center">
                  <span className="font-bold text-slate-200">Total</span>
                  <span className="font-black text-lg text-slate-100">₹{viewingOrder.total.toFixed(2)}</span>
                </div>
              </div>

              {/* Statuses */}
              <div className="grid grid-cols-2 gap-4">
                <div className="p-4 bg-slate-950 rounded-xl border border-slate-800">
                  <p className="text-slate-500 text-xs font-semibold mb-2">Payment Status</p>
                  <Badge variant={viewingOrder.status === 'PAID' ? 'emerald' : 'amber'}>
                    {viewingOrder.paymentStatus}
                  </Badge>
                </div>
                <div className="p-4 bg-slate-950 rounded-xl border border-slate-800">
                  <p className="text-slate-500 text-xs font-semibold mb-2">Bill Status</p>
                  <Badge variant={viewingOrder.billProcessed ? 'sky' : 'slate'}>
                    {viewingOrder.billProcessed ? 'Processed' : 'Not Processed'}
                  </Badge>
                  {viewingOrder.billProcessed && viewingOrder.billProcessedAtUtc && (
                    <p className="text-[10px] text-slate-500 mt-2">
                      {formatDate(viewingOrder.billProcessedAtUtc)}
                    </p>
                  )}
                </div>
              </div>

            </div>
          </div>
        </div>
      )}
    </AppShell>
  );
};
