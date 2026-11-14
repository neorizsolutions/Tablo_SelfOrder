import { useSearchParams } from "react-router-dom";
import React, { useState, useEffect } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary } from '../../../services/api/adminApi';
import {
  BarChart3, IndianRupee, ShoppingBag, Clock, CheckCircle, RefreshCw,
  XCircle, TrendingUp, AlertTriangle, Package, Download, Tag
} from 'lucide-react';

export const ReportsDashboardPage: React.FC = () => {
  const [reports, setReports] = useState<ReportsSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [exporting, setExporting] = useState(false);
  const [searchParams] = useSearchParams();
  const todayOnly = searchParams.get("range") === "today";
  const showItems = todayOnly && searchParams.get("view") === "items";
  const [rangeType, setRangeType] = useState<'today' | 'yesterday' | 'week' | 'month' | 'custom'>(todayOnly ? 'today' : 'week');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (showItems) document.getElementById('items-sold')?.scrollIntoView({ block: 'start' });
  }, [showItems, loading]);

  const getDates = React.useCallback((type: string) => {
    const end = new Date();
    const start = new Date();
    switch (type) {
      case 'today': break;
      case 'yesterday': start.setUTCDate(start.getUTCDate() - 1); end.setUTCDate(end.getUTCDate() - 1); break;
      case 'week': start.setUTCDate(start.getUTCDate() - 6); break;
      case 'month': start.setUTCDate(start.getUTCDate() - 29); break;
      case 'custom': return { start: startDate, end: endDate };
    }
    return {
      start: start.toISOString().split('T')[0],
      end: end.toISOString().split('T')[0],
    };
  }, [startDate, endDate]);

  const loadReports = React.useCallback(async () => {
    setLoading(true); setError(null);
    try {
      const dates = getDates(rangeType);
      if (!dates.start || !dates.end) {
        setError('Please select valid start and end dates.'); setLoading(false); return;
      }
      if (rangeType === 'custom' && new Date(dates.start) > new Date(dates.end)) {
        setError('Please select a valid date range.'); setLoading(false); return;
      }
      const res = await adminApi.getReportsSummary(dates.start, dates.end);
      if (res.succeeded && res.data) {
        setReports(res.data);
      } else {
        setError(res.message ?? 'Failed to retrieve reports.');
      }
    } catch (err) { console.error(err);
      setError('An error occurred loading statistics.');
    } finally {
      setLoading(false);
    }
  }, [rangeType, getDates]);

  const handleExport = async () => {
    setExporting(true);
    try {
      const dates = getDates(rangeType);
      if (!dates.start || !dates.end) {
        setError('Please select valid start and end dates.'); return;
      }
      if (rangeType === 'custom' && new Date(dates.start) > new Date(dates.end)) {
        setError('Please select a valid date range.'); return;
      }
      const blob = await adminApi.exportReportsExcel(dates.start, dates.end);
      const url = window.URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = `TABLO_Report_${dates.start}_to_${dates.end}.xlsx`;
      document.body.appendChild(a);
      a.click();
      a.remove();
      window.URL.revokeObjectURL(url);
    } catch (err) { console.error(err);

      setError('Failed to export reports.');
    } finally {
      setExporting(false);
    }
  };

  useEffect(() => { loadReports(); }, [loadReports]);

  const renderDailySalesChart = () => {
    if (!reports?.dailySales || reports.dailySales.length === 0) {
      return <div className="h-60 flex items-center justify-center text-gray-400 text-xs">No daily sales data available.</div>;
    }
    const data = reports.dailySales.sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
    const maxVal = Math.max(...data.map(d => d.sales), 100);
    const width = 800, height = 240, padding = 40;
    const points = data.map((d, idx) => {
      const x = padding + (idx * (width - padding * 2)) / Math.max(data.length - 1, 1);
      const y = height - padding - (d.sales * (height - padding * 2)) / maxVal;
      return { x, y, ...d };
    });
    const pathData = points.length > 0 ? `M ${points[0].x} ${points[0].y} ` + points.slice(1).map(p => `L ${p.x} ${p.y}`).join(' ') : '';
    const areaData = points.length > 0 ? `${pathData} L ${points[points.length - 1].x} ${height - padding} L ${points[0].x} ${height - padding} Z` : '';

    return (
      <div className="relative w-full overflow-x-auto select-none">
        <svg viewBox={`0 0 ${width} ${height}`} className="w-full min-w-150 h-60">
          {[0, 0.25, 0.5, 0.75, 1].map((ratio, idx) => {
            const y = padding + ratio * (height - padding * 2);
            const val = maxVal - ratio * maxVal;
            return (
              <g key={idx}>
                <line x1={padding} y1={y} x2={width - padding} y2={y} stroke="#e2e8f0" strokeDasharray="4 4" />
                <text x={padding - 10} y={y + 4} textAnchor="end" className="text-[10px] fill-gray-400 font-mono font-medium">₹{val.toFixed(0)}</text>
              </g>
            );
          })}
          {points.length > 0 && <path d={areaData} fill="url(#chartGradient)" opacity="0.2" />}
          {points.length > 0 && <path d={pathData} fill="none" stroke="#10b981" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" />}
          {points.map((p, idx) => (
            <g key={idx} className="group">
              <circle cx={p.x} cy={p.y} r="5" fill="#fff" stroke="#10b981" strokeWidth="2" className="transition-all hover:r-6 cursor-pointer" />
              <title>{`${p.date}: ₹${p.sales.toFixed(2)} (${p.ordersCount} orders)`}</title>
            </g>
          ))}
          {points.map((p, idx) => {
            if (points.length > 15 && idx % 2 !== 0) return null;
            const dateStr = new Date(p.date).toLocaleDateString(undefined, { month: 'short', day: 'numeric', timeZone: 'UTC' });
            return <text key={idx} x={p.x} y={height - 15} textAnchor="middle" className="text-[10px] fill-gray-500 font-medium">{dateStr}</text>;
          })}
          <defs>
            <linearGradient id="chartGradient" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="#10b981" />
              <stop offset="100%" stopColor="#10b981" stopOpacity="0" />
            </linearGradient>
          </defs>
        </svg>
      </div>
    );
  };



  return (
    <AppShell title={showItems ? "Items Sold Today" : todayOnly ? "Today’s Revenue" : "Business Analytics"}>
      <div className="space-y-6 pb-12">
        {/* Controls */}
        <div className="bg-white p-4 border border-gray-100 rounded-2xl shadow-sm flex flex-col lg:flex-row items-center justify-between gap-4">
          <div className="flex flex-wrap gap-2 w-full lg:w-auto">
            {(['today', 'yesterday', 'week', 'month', 'custom'] as const).map(type => (
              <button
                key={type} onClick={() => setRangeType(type)}
                className={`px-4 py-2 rounded-xl text-xs font-bold uppercase tracking-wide transition-all ${
                  rangeType === type ? 'bg-emerald-500 text-white shadow-md shadow-emerald-500/30' : 'bg-gray-50 text-gray-500 hover:bg-gray-100'
                }`}
              >
                {type}
              </button>
            ))}
          </div>

          {rangeType === 'custom' && (
            <div className="flex items-center gap-2 w-full lg:w-auto">
              <input type="date" value={startDate} onChange={e => setStartDate(e.target.value)} className="px-3 py-2 bg-gray-50 border border-gray-200 rounded-xl text-sm text-gray-700 outline-none focus:border-emerald-500 transition-colors" />
              <span className="text-gray-400">—</span>
              <input type="date" value={endDate} onChange={e => setEndDate(e.target.value)} className="px-3 py-2 bg-gray-50 border border-gray-200 rounded-xl text-sm text-gray-700 outline-none focus:border-emerald-500 transition-colors" />
            </div>
          )}

          <div className="flex justify-end gap-3 w-full lg:w-auto">
            <button onClick={handleExport} disabled={loading || exporting} className="px-4 py-2 bg-emerald-50 hover:bg-emerald-100 text-emerald-700 rounded-xl font-semibold text-sm flex items-center transition-colors disabled:opacity-50">
              <Download className={`w-4 h-4 mr-2 ${exporting ? 'animate-bounce' : ''}`} /> Export Excel
            </button>
            <button onClick={loadReports} disabled={loading} className="p-2 bg-gray-50 hover:bg-gray-100 rounded-xl text-gray-600 disabled:opacity-50 transition-colors">
              <RefreshCw className={`w-5 h-5 ${loading ? 'animate-spin' : ''}`} />
            </button>
          </div>
        </div>

        {error && <div className="bg-red-50 border border-red-100 text-red-600 p-4 rounded-xl text-sm">{error}</div>}

        {/* Level 1: Core Financial KPIs */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-5">
          <Card className="border-none shadow-sm hover:shadow-md transition-shadow">
            <CardHeader className="pb-2 flex flex-row items-center justify-between">
              <span className="text-sm font-bold text-gray-500">Gross Sales</span>
              <div className="p-2.5 bg-emerald-100 rounded-xl text-emerald-600"><IndianRupee className="w-5 h-5" /></div>
            </CardHeader>
            <CardContent>
              <div className="text-3xl font-black text-gray-900">{loading ? '...' : `₹${(reports?.totalRevenue ?? 0).toFixed(2)}`}</div>
            </CardContent>
          </Card>

          <Card className="border-none shadow-sm hover:shadow-md transition-shadow">
            <CardHeader className="pb-2 flex flex-row items-center justify-between">
              <span className="text-sm font-bold text-gray-500">Total Orders</span>
              <div className="p-2.5 bg-blue-100 rounded-xl text-blue-600"><ShoppingBag className="w-5 h-5" /></div>
            </CardHeader>
            <CardContent>
              <div className="text-3xl font-black text-gray-900">{loading ? '...' : reports?.totalOrders ?? 0}</div>
            </CardContent>
          </Card>

          <Card className="border-none shadow-sm hover:shadow-md transition-shadow">
            <CardHeader className="pb-2 flex flex-row items-center justify-between">
              <span className="text-sm font-bold text-gray-500">Avg Order Value</span>
              <div className="p-2.5 bg-purple-100 rounded-xl text-purple-600"><TrendingUp className="w-5 h-5" /></div>
            </CardHeader>
            <CardContent>
              <div className="text-3xl font-black text-gray-900">{loading ? '...' : `₹${(reports?.averageOrderValue ?? 0).toFixed(2)}`}</div>
            </CardContent>
          </Card>

          <Card className="border-none shadow-sm hover:shadow-md transition-shadow">
            <CardHeader className="pb-2 flex flex-row items-center justify-between">
              <span className="text-sm font-bold text-gray-500">Items Sold</span>
              <div className="p-2.5 bg-amber-100 rounded-xl text-amber-600"><Package className="w-5 h-5" /></div>
            </CardHeader>
            <CardContent>
              <div className="text-3xl font-black text-gray-900">{loading ? '...' : reports?.totalItemsSold ?? 0}</div>
            </CardContent>
          </Card>
        </div>


        <p className="mb-4 text-sm text-gray-600">
          Both selected dates are included in UTC. Order counts and order revenue use order dates.
          Cash and online payments use payment record dates. If there are no qualifying payment records,
          the breakdown estimates collections from paid orders by channel.
        </p>
        <div className="grid grid-cols-1 sm:grid-cols-2 gap-5">
          <Card className="border-none shadow-sm bg-linear-to-r from-emerald-50 to-white border border-emerald-100">
            <CardHeader className="pb-1 px-5 pt-4 flex flex-row items-center justify-between">
              <span className="text-xs font-bold text-emerald-800 uppercase tracking-wider">Cash collected</span>
              <span className="text-xs font-bold px-2.5 py-0.5 rounded-full bg-emerald-100 text-emerald-800">
                {reports?.counterOrdersCount ?? 0} counter orders
              </span>
            </CardHeader>
            <CardContent className="px-5 pb-4">
              <div className="text-2xl font-black text-emerald-950">
                {loading ? '...' : `₹${(reports?.cashRevenue ?? 0).toFixed(2)}`}
              </div>
              <p className="text-xs text-emerald-700 mt-1">Walk-in orders billed at counter</p>
            </CardContent>
          </Card>

          <Card className="border-none shadow-sm bg-linear-to-r from-sky-50 to-white border border-sky-100">
            <CardHeader className="pb-1 px-5 pt-4 flex flex-row items-center justify-between">
              <span className="text-xs font-bold text-sky-800 uppercase tracking-wider">Online payments</span>
              <span className="text-xs font-bold px-2.5 py-0.5 rounded-full bg-sky-100 text-sky-800">
                {reports?.onlineOrdersCount ?? 0} online orders
              </span>
            </CardHeader>
            <CardContent className="px-5 pb-4">
              <div className="text-2xl font-black text-sky-950">
                {loading ? '...' : `₹${(reports?.onlineRevenue ?? 0).toFixed(2)}`}
              </div>
              <p className="text-xs text-sky-700 mt-1">Customer mobile orders via QR</p>


            </CardContent>
          </Card>
        </div>

        {/* Level 2: Operations Pipeline & Revenue Chart */}
        <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
          <div className="lg:col-span-2">
            <Card className="h-full border-none shadow-sm">
              <CardHeader>
                <CardTitle className="text-lg flex items-center"><BarChart3 className="w-5 h-5 mr-2 text-emerald-500" /> Revenue Timeline</CardTitle>
                <CardDescription>Daily sales performance over selected period</CardDescription>
              </CardHeader>
              <CardContent>
                {loading ? <div className="h-60 flex items-center justify-center text-gray-400"><RefreshCw className="w-6 h-6 animate-spin mr-2" /> Loading timeline...</div> : renderDailySalesChart()}
              </CardContent>
            </Card>
          </div>
          <div className="flex flex-col gap-5">
            <Card className="flex-1 border-none shadow-sm bg-linear-to-br from-emerald-500 to-emerald-600 text-white">
              <CardHeader className="pb-2">
                <CardTitle className="text-white text-lg flex items-center"><CheckCircle className="w-5 h-5 mr-2" /> Completed</CardTitle>
                <CardDescription className="text-emerald-100">Successfully handed over</CardDescription>
              </CardHeader>
              <CardContent>
                <div className="text-4xl font-black">{loading ? '...' : reports?.completedOrders ?? 0}</div>
              </CardContent>
            </Card>
            <div className="grid grid-cols-2 gap-5 flex-1">
              <Card className="border-none shadow-sm">
                <CardHeader className="pb-1 px-4 pt-4"><CardTitle className="text-sm text-gray-500 flex items-center"><Clock className="w-4 h-4 mr-1" /> Pending</CardTitle></CardHeader>
                <CardContent className="px-4 pb-4"><div className="text-2xl font-bold text-gray-900">{loading ? '...' : reports?.pendingOrders ?? 0}</div></CardContent>
              </Card>
              <Card className="border-none shadow-sm">
                <CardHeader className="pb-1 px-4 pt-4"><CardTitle className="text-sm text-gray-500 flex items-center"><XCircle className="w-4 h-4 mr-1 text-red-400" /> Cancelled</CardTitle></CardHeader>
                <CardContent className="px-4 pb-4"><div className="text-2xl font-bold text-red-600">{loading ? '...' : reports?.cancelledOrders ?? 0}</div></CardContent>
              </Card>
            </div>
          </div>
        </div>



        <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
          <Card className="border-none shadow-sm">
            <CardHeader>
              <CardTitle className="text-lg flex items-center"><span id="items-sold" className="scroll-mt-24" /><Tag className="w-5 h-5 mr-2 text-amber-500" /> {showItems ? "Items sold by menu item" : "Top Selling Items"}</CardTitle>
            </CardHeader>
            <CardContent>
              {loading ? <p className="text-sm text-gray-400">Loading...</p> : !reports?.popularItems?.length ? <p className="text-sm text-gray-400">No item data.</p> : (
                <div className="divide-y divide-gray-100">
                  {(showItems ? reports.popularItems : reports.popularItems.slice(0, 5)).map((item, i) => (
                    <div key={i} className="flex justify-between items-center py-3">
                      <div className="flex items-center gap-3">
                        <span className="w-6 h-6 rounded-full bg-amber-100 text-amber-700 flex items-center justify-center font-bold text-xs">{i + 1}</span>
                        <span className="font-medium text-gray-800">{item.itemName}</span>
                      </div>
                      <div className="text-right">
                        <div className="font-bold text-gray-900">₹{item.totalSales.toFixed(2)}</div>
                        <div className="text-xs text-gray-500">{item.quantity} sold</div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>



          <Card className="border-none shadow-sm bg-gray-50">
            <CardHeader>
              <CardTitle className="text-lg flex items-center"><AlertTriangle className="w-5 h-5 mr-2 text-rose-500" /> Inventory Alerts</CardTitle>
            </CardHeader>
            <CardContent>
              {loading ? <p className="text-sm text-gray-400">Loading...</p> : (
                <div className="space-y-4">
                  <div className="flex justify-between items-center p-3 bg-white rounded-xl shadow-sm border border-gray-100">
                    <span className="text-sm text-gray-600">Tracked Items</span>
                    <span className="font-bold">{reports?.inventorySummary?.totalStockTrackedItems ?? 0}</span>
                  </div>
                  {!reports?.inventoryAlerts?.length ? (
                     <div className="text-center p-4 bg-emerald-50 rounded-xl text-emerald-600 text-sm font-medium">All items are well stocked!</div>
                  ) : (
                    <div className="space-y-2 mt-2 max-h-48 overflow-y-auto pr-1">
                      {reports.inventoryAlerts.map((alert, i) => (
                        <div key={i} className={`p-3 rounded-xl border flex justify-between items-center ${alert.status === 'Out of Stock' ? 'bg-rose-50 border-rose-100 text-rose-700' : 'bg-amber-50 border-amber-100 text-amber-700'}`}>
                          <div>
                            <div className="font-bold text-sm">{alert.itemName}</div>
                            <div className="text-xs opacity-80">{alert.status}</div>
                          </div>
                          <div className="text-xl font-black">{alert.currentAvailableStock}</div>
                        </div>
                      ))}
                    </div>
                  )}
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </AppShell>
  );
};

