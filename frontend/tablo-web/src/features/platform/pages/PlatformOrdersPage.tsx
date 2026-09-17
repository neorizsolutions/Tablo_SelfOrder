import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformOrders } from '../../../services/api';
import type { PlatformOrderResponse } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Input } from '../../../components/ui/Input';

export const PlatformOrdersPage: React.FC = () => {
  const [orders, setOrders] = useState<PlatformOrderResponse[]>([]);
  const [loading, setLoading] = useState(true);
  
  const [searchQuery, setSearchQuery] = useState('');
  const [paymentFilter, setPaymentFilter] = useState('ALL');
  const [statusFilter, setStatusFilter] = useState('ALL');

  useEffect(() => {
    loadOrders();
  }, []);

  const loadOrders = async () => {
    try {
      setLoading(true);
      const res = await fetchPlatformOrders();
      if (res.succeeded && res.data) {
        setOrders(res.data);
      }
    } catch (err) {
      
    } finally {
      setLoading(false);
    }
  };

  const filteredOrders = orders.filter(o => {
    const matchesSearch = o.restaurantName.toLowerCase().includes(searchQuery.toLowerCase()) || 
                          o.orderNumber.toLowerCase().includes(searchQuery.toLowerCase());
    const matchesPayment = paymentFilter === 'ALL' ? true : o.paymentStatus.toUpperCase() === paymentFilter;
    const matchesStatus = statusFilter === 'ALL' ? true : o.status.toUpperCase() === statusFilter;
    return matchesSearch && matchesPayment && matchesStatus;
  });

  return (
    <AppShell>
      <div className="space-y-6">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Platform Orders</h1>
          <p className="text-gray-500 text-sm mt-1">View all authorized orders across the platform.</p>
        </div>

        {/* Filters */}
        <div className="bg-gray-50 p-4 border border-gray-200 rounded-2xl flex flex-col md:flex-row gap-4 select-none">
          <Input 
            placeholder="Search by restaurant or order number..." 
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="bg-gray-50 text-gray-900 border-gray-200 w-full md:w-64"
          />
          <div className="flex gap-2 items-center text-xs">
            <span className="text-gray-400 font-bold uppercase mr-2">Payment</span>
            {['ALL', 'SUCCESS', 'PENDING'].map(f => (
              <button 
                key={f}
                onClick={() => setPaymentFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${paymentFilter === f ? 'bg-purple-600 text-white' : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'}`}
              >
                {f}
              </button>
            ))}
          </div>
          <div className="flex gap-2 items-center text-xs">
            <span className="text-gray-400 font-bold uppercase mr-2">Status</span>
            {['ALL', 'PAID', 'PREPARING', 'READYFORCOLLECTION', 'COMPLETED', 'CANCELLED'].map(f => (
              <button 
                key={f}
                onClick={() => setStatusFilter(f)}
                className={`px-3 py-1.5 rounded-lg transition-all ${statusFilter === f ? 'bg-purple-600 text-white' : 'bg-gray-50 text-gray-500 hover:text-gray-900 border border-gray-200'}`}
              >
                {f === 'READYFORCOLLECTION' ? 'READY' : f}
              </button>
            ))}
          </div>
        </div>

        <Card>
          <CardHeader>
            <CardTitle>Orders Directory</CardTitle>
          </CardHeader>
          <CardContent>
            {loading ? (
              <div className="flex justify-center items-center h-32">
                <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-purple-600"></div>
              </div>
            ) : filteredOrders.length === 0 ? (
              <p className="text-sm text-gray-500 py-4">No orders found.</p>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead className="text-xs text-gray-500 bg-gray-50 uppercase">
                    <tr>
                      <th className="px-4 py-3">Order Number</th>
                      <th className="px-4 py-3">Restaurant</th>
                      <th className="px-4 py-3">Date/Time</th>
                      <th className="px-4 py-3">Amount</th>
                      <th className="px-4 py-3">Payment</th>
                      <th className="px-4 py-3">Collection</th>
                    </tr>
                  </thead>
                  <tbody>
                    {filteredOrders.map((o) => (
                      <tr key={o.id} className="border-b">
                        <td className="px-4 py-3 font-medium font-mono text-xs">{o.orderNumber}</td>
                        <td className="px-4 py-3 font-semibold text-gray-900">{o.restaurantName}</td>
                        <td className="px-4 py-3 text-gray-500 text-xs">
                          {new Date(o.createdUtc).toLocaleString()}
                        </td>
                        <td className="px-4 py-3 font-bold text-emerald-600">₹{o.total.toFixed(2)}</td>
                        <td className="px-4 py-3">
                          <span className={`px-2 py-1 rounded-full text-[10px] font-bold ${o.paymentStatus.toUpperCase() === 'SUCCESS' ? 'bg-green-100 text-green-700' : 'bg-amber-100 text-amber-700'}`}>
                            {o.paymentStatus.toUpperCase()}
                          </span>
                        </td>
                        <td className="px-4 py-3">
                          <span className="px-2 py-1 rounded-full text-[10px] font-bold bg-gray-100 text-gray-700">
                            {o.status.toUpperCase()}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </AppShell>
  );
};
