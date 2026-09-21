import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { fetchPlatformOrders } from '../../../services/api';
import type { PlatformOrderResponse } from '../../../services/api';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Input } from '../../../components/ui/Input';

export const PlatformOrdersPage: React.FC = () => {
  const [items, setItems] = useState<PlatformOrderResponse[]>([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [loading, setLoading] = useState(true);
  
  const [page, setPage] = useState(1);
  const pageSize = 20;
  const [searchQuery, setSearchQuery] = useState('');
  const [paymentFilter, setPaymentFilter] = useState('ALL');
  const [statusFilter, setStatusFilter] = useState('ALL');
  const sortBy = 'createdUtc';
  const sortDirection = 'desc';

  useEffect(() => {
    const delayDebounceFn = setTimeout(() => {
      loadOrders();
    }, 300);
    return () => clearTimeout(delayDebounceFn);
  }, [page, pageSize, searchQuery, paymentFilter, statusFilter, sortBy, sortDirection]);

  useEffect(() => {
    setPage(1);
  }, [searchQuery, paymentFilter, statusFilter, sortBy, sortDirection, pageSize]);

  const loadOrders = async () => {
    try {
      setLoading(true);
      const paymentStatus = paymentFilter === 'ALL' ? undefined : paymentFilter;
      const status = statusFilter === 'ALL' ? undefined : statusFilter;
      const res = await fetchPlatformOrders(page, pageSize, searchQuery, status, paymentStatus, sortBy, sortDirection);
      if (res.succeeded && res.data) {
        setItems(res.data.items || []);
        setTotalCount(res.data.totalCount);
        setTotalPages(res.data.totalPages);
      }
    } catch (err) { console.error(err);
      console.error(err);
    } finally {
      setLoading(false);
    }
  };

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
            ) : items.length === 0 ? (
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
                    {items.map((o) => (
                      <tr key={o.id} className="border-b">
                        <td className="px-4 py-3 font-medium font-mono text-xs">{o.orderNumber}</td>
                        <td className="px-4 py-3 font-semibold text-gray-900">{o.restaurantName}</td>
                        <td className="px-4 py-3 text-gray-500 text-xs">
                          {new Date(o.createdAtUtc).toLocaleString()}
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

            {/* Pagination Controls */}
            {!loading && totalPages > 1 && (
              <div className="flex items-center justify-between border-t border-gray-200 bg-white px-4 py-3 sm:px-6 mt-4 rounded-b-xl">
                <div className="hidden sm:flex sm:flex-1 sm:items-center sm:justify-between">
                  <div>
                    <p className="text-sm text-gray-700">
                      Showing <span className="font-medium">{(page - 1) * pageSize + 1}</span> to <span className="font-medium">{Math.min(page * pageSize, totalCount)}</span> of{' '}
                      <span className="font-medium">{totalCount}</span> results
                    </p>
                  </div>
                  <div>
                    <nav className="isolate inline-flex -space-x-px rounded-md shadow-sm" aria-label="Pagination">
                      <button
                        onClick={() => setPage(p => Math.max(1, p - 1))}
                        disabled={page === 1}
                        className="relative inline-flex items-center rounded-l-md px-2 py-2 text-gray-400 ring-1 ring-inset ring-gray-300 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50"
                      >
                        <span className="sr-only">Previous</span>
                        &larr;
                      </button>
                      <span className="relative inline-flex items-center px-4 py-2 text-sm font-semibold text-gray-900 ring-1 ring-inset ring-gray-300 focus:outline-offset-0">
                        {page} / {totalPages}
                      </span>
                      <button
                        onClick={() => setPage(p => Math.min(totalPages, p + 1))}
                        disabled={page === totalPages}
                        className="relative inline-flex items-center rounded-r-md px-2 py-2 text-gray-400 ring-1 ring-inset ring-gray-300 hover:bg-gray-50 focus:z-20 focus:outline-offset-0 disabled:opacity-50"
                      >
                        <span className="sr-only">Next</span>
                        &rarr;
                      </button>
                    </nav>
                  </div>
                </div>
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </AppShell>
  );
};
