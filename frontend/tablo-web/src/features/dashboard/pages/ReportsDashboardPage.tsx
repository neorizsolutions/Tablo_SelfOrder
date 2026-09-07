import React, { useState, useEffect } from 'react';
// Reports page for restaurant administration metrics
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { adminApi } from '../../../services/api/adminApi';
import type { ReportsSummary } from '../../../services/api/adminApi';
import {
  BarChart3,
  IndianRupee,
  ShoppingBag,
  Clock,
  CheckCircle,
  RefreshCw
} from 'lucide-react';

export const ReportsDashboardPage: React.FC = () => {
  const [reports, setReports] = useState<ReportsSummary | null>(null);
  const [loading, setLoading] = useState(true);
  const [rangeType, setRangeType] = useState<'today' | 'yesterday' | 'week' | 'month' | 'custom'>('week');
  const [startDate, setStartDate] = useState('');
  const [endDate, setEndDate] = useState('');
  const [error, setError] = useState<string | null>(null);

  const getDates = (type: string) => {
    const end = new Date();
    const start = new Date();

    switch (type) {
      case 'today':
        break;
      case 'yesterday':
        start.setDate(start.getDate() - 1);
        end.setDate(end.getDate() - 1);
        break;
      case 'week':
        start.setDate(start.getDate() - 7);
        break;
      case 'month':
        start.setDate(start.getDate() - 30);
        break;
      case 'custom':
        return { start: startDate, end: endDate };
    }
    return {
      start: start.toISOString().split('T')[0],
      end: end.toISOString().split('T')[0],
    };
  };

  const loadReports = async () => {
    setLoading(true);
    setError(null);
    try {
      const dates = getDates(rangeType);
      if (!dates.start || !dates.end) {
        setError('Please select valid start and end dates.');
        setLoading(false);
        return;
      }
      const res = await adminApi.getReportsSummary(dates.start, dates.end);
      if (res.succeeded && res.data) {
        setReports(res.data);
      } else {
        setError(res.message ?? 'Failed to retrieve reports.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred loading statistics.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadReports();
  }, [rangeType, startDate, endDate]);

  // Compute SVG chart coordinates
  const renderChart = () => {
    if (!reports?.dailySales || reports.dailySales.length === 0) {
      return (
        <div className="h-60 flex items-center justify-center text-slate-500 text-xs">
          No daily sales statistics available for this range.
        </div>
      );
    }

    const salesData = reports.dailySales.sort((a, b) => new Date(a.date).getTime() - new Date(b.date).getTime());
    const maxVal = Math.max(...salesData.map(d => d.sales), 100);
    const width = 600;
    const height = 240;
    const padding = 40;

    const points = salesData.map((d, idx) => {
      const x = padding + (idx * (width - padding * 2)) / Math.max(salesData.length - 1, 1);
      const y = height - padding - (d.sales * (height - padding * 2)) / maxVal;
      return { x, y, ...d };
    });

    const pathData = points.length > 0 
      ? `M ${points[0].x} ${points[0].y} ` + points.slice(1).map(p => `L ${p.x} ${p.y}`).join(' ')
      : '';

    const areaData = points.length > 0
      ? `${pathData} L ${points[points.length - 1].x} ${height - padding} L ${points[0].x} ${height - padding} Z`
      : '';

    return (
      <div className="relative w-full overflow-x-auto select-none">
        <svg viewBox={`0 0 ${width} ${height}`} className="w-full min-w-[500px] h-60 text-slate-400">
          {/* Grids */}
          {[0, 0.25, 0.5, 0.75, 1].map((ratio, idx) => {
            const y = padding + ratio * (height - padding * 2);
            const val = maxVal - ratio * maxVal;
            return (
              <g key={idx}>
                <line
                  x1={padding}
                  y1={y}
                  x2={width - padding}
                  y2={y}
                  stroke="#1e293b"
                  strokeWidth="1"
                  strokeDasharray="4 4"
                />
                <text x={padding - 10} y={y + 4} textAnchor="end" className="text-[9px] fill-slate-500 font-mono font-bold">
                  ₹{val.toFixed(0)}
                </text>
              </g>
            );
          })}

          {/* Area under curve */}
          {points.length > 0 && (
            <path
              d={areaData}
              fill="url(#chartGradient)"
              opacity="0.15"
            />
          )}

          {/* Line Path */}
          {points.length > 0 && (
            <path
              d={pathData}
              fill="none"
              stroke="#f59e0b"
              strokeWidth="2.5"
              strokeLinecap="round"
              strokeLinejoin="round"
            />
          )}

          {/* Points */}
          {points.map((p, idx) => (
            <g key={idx} className="group">
              <circle
                cx={p.x}
                cy={p.y}
                r="4.5"
                fill="#f59e0b"
                stroke="#0f172a"
                strokeWidth="1.5"
                className="transition-all duration-200 hover:r-6 cursor-pointer"
              />
              <title>{`${p.date}: ₹${p.sales.toFixed(2)} (${p.ordersCount} orders)`}</title>
            </g>
          ))}

          {/* X Axis labels */}
          {points.map((p, idx) => {
            if (points.length > 10 && idx % 2 !== 0) return null; // simplify labels for long range
            const dateStr = new Date(p.date).toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
            return (
              <text
                key={idx}
                x={p.x}
                y={height - 12}
                textAnchor="middle"
                className="text-[9px] fill-slate-500 font-semibold"
              >
                {dateStr}
              </text>
            );
          })}

          {/* Gradients */}
          <defs>
            <linearGradient id="chartGradient" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="#f59e0b" />
              <stop offset="100%" stopColor="#f59e0b" stopOpacity="0" />
            </linearGradient>
          </defs>
        </svg>
      </div>
    );
  };

  return (
    <AppShell title="Reports & Performance">
      <div className="space-y-6">
        {/* Filter Toolbar */}
        <div className="bg-slate-900/60 p-4 border border-slate-800 rounded-2xl flex flex-col lg:flex-row items-center justify-between gap-4 select-none">
          <div className="flex flex-wrap gap-2 w-full lg:w-auto">
            {(['today', 'yesterday', 'week', 'month', 'custom'] as const).map(type => (
              <button
                key={type}
                onClick={() => setRangeType(type)}
                className={`px-3 py-1.5 rounded-lg text-xs font-semibold uppercase tracking-wider transition-all cursor-pointer ${
                  rangeType === type
                    ? 'bg-amber-500 text-slate-950 shadow-md shadow-amber-500/10'
                    : 'bg-slate-950/60 text-slate-400 hover:text-slate-200 border border-slate-800'
                }`}
              >
                {type}
              </button>
            ))}
          </div>

          {rangeType === 'custom' && (
            <div className="flex items-center gap-2 w-full lg:w-auto">
              <input
                type="date"
                value={startDate}
                onChange={e => setStartDate(e.target.value)}
                className="p-1.5 bg-slate-950 border border-slate-850 rounded-lg text-xs text-slate-200 focus:outline-none"
              />
              <span className="text-slate-500 text-xs">—</span>
              <input
                type="date"
                value={endDate}
                onChange={e => setEndDate(e.target.value)}
                className="p-1.5 bg-slate-950 border border-slate-850 rounded-lg text-xs text-slate-200 focus:outline-none"
              />
            </div>
          )}

          <div className="flex justify-end w-full lg:w-auto">
            <button
              onClick={loadReports}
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

        {/* Real Metrics Row */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-6">
          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Total Sales</span>
              <div className="p-2 bg-amber-500/10 rounded-lg text-amber-400">
                <IndianRupee className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : `₹${(reports?.totalRevenue ?? 0).toFixed(2)}`}
              </div>
              <p className="text-[10px] text-slate-500 mt-1 uppercase tracking-wider">Authoritative Gross Revenue</p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Total Orders</span>
              <div className="p-2 bg-sky-500/10 rounded-lg text-sky-400">
                <ShoppingBag className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : reports?.totalOrders ?? 0}
              </div>
              <p className="text-[10px] text-slate-500 mt-1 uppercase tracking-wider">Gross counts processed</p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Completed</span>
              <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
                <CheckCircle className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : reports?.completedOrders ?? 0}
              </div>
              <p className="text-[10px] text-slate-500 mt-1 uppercase tracking-wider">Orders collected at counter</p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-semibold text-slate-400 uppercase tracking-wider">Pending Handover</span>
              <div className="p-2 bg-purple-500/10 rounded-lg text-purple-400">
                <Clock className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-black text-slate-100">
                {loading ? '...' : reports?.pendingOrders ?? 0}
              </div>
              <p className="text-[10px] text-slate-500 mt-1 uppercase tracking-wider">Paid / preparing orders queue</p>
            </CardContent>
          </Card>
        </div>

        {/* Daily Sales Chart */}
        <Card className="bg-slate-950/40 backdrop-blur-md">
          <CardHeader>
            <div>
              <CardTitle className="text-base flex items-center gap-2">
                <BarChart3 className="w-5 h-5 text-amber-500" /> Daily Revenue Line Chart
              </CardTitle>
              <CardDescription>Server-side sales timeline data points</CardDescription>
            </div>
          </CardHeader>
          <CardContent>
            {loading ? (
              <div className="h-60 flex items-center justify-center text-slate-500 text-sm">
                <RefreshCw className="w-6 h-6 animate-spin mr-2" /> Loading timeline data...
              </div>
            ) : (
              renderChart()
            )}
          </CardContent>
        </Card>

        {/* Bottom Details Grid */}
        <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
          {/* Top Selling Items */}
          <Card className="bg-slate-950/40">
            <CardHeader>
              <CardTitle className="text-sm">Popular Menu Items</CardTitle>
              <CardDescription>Highest quantities ordered within range</CardDescription>
            </CardHeader>
            <CardContent>
              {loading ? (
                <p className="text-xs text-slate-500">Loading top products...</p>
              ) : !reports?.popularItems || reports.popularItems.length === 0 ? (
                <p className="text-xs text-slate-500">No items records found.</p>
              ) : (
                <div className="divide-y divide-slate-800/60">
                  {reports.popularItems.map((item, idx) => (
                    <div key={idx} className="flex justify-between items-center py-2.5 text-xs">
                      <div className="flex items-center gap-2">
                        <span className="w-5 h-5 rounded bg-slate-900 border border-slate-800 flex items-center justify-center font-bold text-slate-400">
                          {idx + 1}
                        </span>
                        <span className="font-semibold text-slate-200">{item.itemName}</span>
                      </div>
                      <div className="flex items-center gap-4">
                        <span className="text-slate-400">{item.quantity} units</span>
                        <span className="font-bold text-slate-100">₹{item.totalSales.toFixed(2)}</span>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>

          {/* Payment Gateways Breakdown */}
          <Card className="bg-slate-950/40">
            <CardHeader>
              <CardTitle className="text-sm">Gateway Payments Breakdown</CardTitle>
              <CardDescription>Payment status summaries grouped by methods</CardDescription>
            </CardHeader>
            <CardContent>
              {loading ? (
                <p className="text-xs text-slate-500">Loading payment distribution...</p>
              ) : !reports?.paymentSummary || reports.paymentSummary.length === 0 ? (
                <p className="text-xs text-slate-500">No payment transaction records found.</p>
              ) : (
                <div className="divide-y divide-slate-800/60">
                  {reports.paymentSummary.map((p, idx) => (
                    <div key={idx} className="flex justify-between items-center py-2.5 text-xs">
                      <div>
                        <span className="font-semibold text-slate-200 capitalize">{p.gateway}</span>
                        <span className="text-[10px] text-slate-500 block">{p.count} payments</span>
                      </div>
                      <span className="font-bold text-slate-100">₹{p.totalAmount.toFixed(2)}</span>
                    </div>
                  ))}
                </div>
              )}
            </CardContent>
          </Card>
        </div>
      </div>
    </AppShell>
  );
};
