import { NavLink } from "react-router-dom";
import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { Shield, ShieldAlert, Activity, FileText } from 'lucide-react';
import { fetchAuditLogs, type AuditLogResponse } from '../../../services/api';

export const PlatformAuditLogsPage: React.FC = () => {
  const [logs, setLogs] = useState<AuditLogResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const pageSize = 20;

  const urlParams = new URLSearchParams(window.location.search);
  const correlationId = urlParams.get('correlationId') || undefined;

  const loadLogs = React.useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await fetchAuditLogs(page, pageSize, undefined, undefined, undefined, undefined, correlationId);
      if (res.succeeded && res.data) {
        setLogs(res.data.items);
        setTotalPages(res.data.totalPages);
      } else {
        setError(res.message || 'Failed to load audit logs.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred while fetching audit logs.');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, correlationId]);

  useEffect(() => {
    loadLogs();
  }, [loadLogs]);

  const getActionColor = (action: number) => {
    switch (action) {
      case 1: return 'bg-emerald-100 text-emerald-700 border-emerald-200'; // Created
      case 2: return 'bg-blue-100 text-blue-700 border-blue-200'; // Updated
      case 3: return 'bg-emerald-100 text-emerald-700 border-emerald-200'; // Activated
      case 4: return 'bg-orange-100 text-orange-700 border-orange-200'; // Deactivated
      case 5: return 'bg-rose-100 text-rose-700 border-rose-200'; // Blocked
      case 6: return 'bg-teal-100 text-teal-700 border-teal-200'; // Restored
      default: return 'bg-gray-100 text-gray-700 border-gray-200';
    }
  };

  const getActionIcon = (action: number) => {
    switch (action) {
      case 5: return <ShieldAlert className="w-4 h-4 mr-1 inline" />;
      case 6: return <Shield className="w-4 h-4 mr-1 inline" />;
      default: return <Activity className="w-4 h-4 mr-1 inline" />;
    }
  };

  return (
    <AppShell>
      <nav aria-label="Log views" className="mb-4 flex gap-4 text-sm">
        <NavLink className={({ isActive }) => isActive ? 'font-bold text-emerald-800' : 'underline'} to="/platform/audit-logs">Audit Logs</NavLink>
        <NavLink className={({ isActive }) => isActive ? 'font-bold text-emerald-800' : 'underline'} to="/platform/exception-logs">Exception Logs</NavLink>
      </nav>
      <div className="space-y-6">
        <div>
          <h1 className="text-3xl font-bold text-gray-900">Audit Logs</h1>
          <p className="text-gray-500 mt-1">Immutable administrative actions history.</p>
        </div>

        <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
          <CardHeader className="pb-2 border-b border-gray-100 flex flex-row items-center justify-between">
            <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
              <FileText className="w-5 h-5 text-indigo-500" />
              Event History
            </CardTitle>
            <button onClick={loadLogs} className="text-indigo-600 hover:text-indigo-800 text-sm font-semibold">
              Refresh
            </button>
          </CardHeader>
          <CardContent className="p-0">
            {loading && logs.length === 0 ? (
              <div className="p-8 text-center text-gray-500 font-bold">Loading audit logs...</div>
            ) : error ? (
              <div className="p-8 text-center text-red-500 font-bold">{error}</div>
            ) : logs.length === 0 ? (
              <div className="p-12 text-center text-gray-500">
                <Shield className="w-12 h-12 mx-auto text-gray-300 mb-4" />
                <h3 className="text-lg font-bold text-gray-700">No events found</h3>
                <p>There are no audit logs recorded yet.</p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead className="bg-gray-50 text-gray-500 uppercase text-xs font-bold border-b border-gray-200">
                    <tr>
                      <th className="px-6 py-4">Timestamp (UTC)</th>
                      <th className="px-6 py-4">Action</th>
                      <th className="px-6 py-4">Restaurant</th>
                      <th className="px-6 py-4">Actor</th>
                      <th className="px-6 py-4">Reason / Details</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-100 bg-white">
                    {logs.map((log) => (
                      <tr key={log.id} className="hover:bg-gray-50 transition-colors">
                        <td className="px-6 py-4 whitespace-nowrap text-gray-500 font-mono text-xs">
                          {new Date(log.timestampUtc).toLocaleString()}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap">
                          <span className={`px-2 py-1 rounded-md text-xs font-bold border ${getActionColor(log.action)}`}>
                            {getActionIcon(log.action)}
                            {log.actionName}
                          </span>
                        </td>
                        <td className="px-6 py-4">
                          {log.restaurantName ? (
                            <div className="font-semibold text-gray-900">{log.restaurantName}</div>
                          ) : (
                            <span className="text-gray-400 italic">Platform-wide</span>
                          )}
                          {log.restaurantId && <div className="text-xs text-gray-400 font-mono">{log.restaurantId}</div>}
                        </td>
                        <td className="px-6 py-4">
                          <div className="font-semibold text-gray-700">{log.actorRole}</div>
                          <div className="text-xs text-gray-400 font-mono">{log.actorUserId}</div>
                        </td>
                        <td className="px-6 py-4 text-gray-600 max-w-xs truncate">
                          {log.details || log.reason || <span className="text-gray-300">—</span>}
                          {log.correlationId && (
                            <div className="mt-1">
                              <a 
                                href={`/platform/exception-logs?correlationId=${log.correlationId}`}
                                className="text-xs font-mono text-indigo-500 hover:text-indigo-700 flex items-center"
                                title="View related exceptions"
                              >
                                {log.correlationId}
                              </a>
                            </div>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            
            {/* Pagination Controls */}
            {totalPages > 1 && (
              <div className="p-4 border-t border-gray-100 flex items-center justify-between bg-gray-50">
                <button 
                  onClick={() => setPage(p => Math.max(1, p - 1))}
                  disabled={page === 1 || loading}
                  className="px-4 py-2 border border-gray-200 rounded-lg text-sm font-semibold text-gray-700 hover:bg-white disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  Previous
                </button>
                <div className="text-sm text-gray-500 font-medium">
                  Page {page} of {totalPages}
                </div>
                <button 
                  onClick={() => setPage(p => Math.min(totalPages, p + 1))}
                  disabled={page === totalPages || loading}
                  className="px-4 py-2 border border-gray-200 rounded-lg text-sm font-semibold text-gray-700 hover:bg-white disabled:opacity-50 disabled:cursor-not-allowed"
                >
                  Next
                </button>
              </div>
            )}
          </CardContent>
        </Card>
      </div>
    </AppShell>
  );
};

