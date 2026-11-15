import { NavLink } from "react-router-dom";
import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { AlertTriangle, ServerCrash, Search, X } from 'lucide-react';
import { fetchExceptionLogs, type ExceptionLogResponse, type ExceptionDetail } from '../../../services/api';

export const PlatformExceptionLogsPage: React.FC = () => {
  const [logs, setLogs] = useState<ExceptionLogResponse[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  
  const [page, setPage] = useState(1);
  const [totalPages, setTotalPages] = useState(1);
  const pageSize = 20;

  const urlParams = new URLSearchParams(window.location.search);
  const initialCorrelationId = urlParams.get('correlationId') || '';
  const [correlationId, setCorrelationId] = useState(initialCorrelationId);
  const [searchInput, setSearchInput] = useState(initialCorrelationId);

  const [selectedLog, setSelectedLog] = useState<ExceptionLogResponse | null>(null);

  const loadLogs = React.useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await fetchExceptionLogs(page, pageSize, correlationId || undefined);
      
      if (res.succeeded && res.data) {
        setLogs(res.data.items);
        setTotalPages(res.data.totalPages);
      } else {
        setError(res.message || 'Unable to load exception logs.');
      }
    } catch (err) {
      console.error(err);
      setError('Unable to load exception logs.');
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, correlationId]);

  useEffect(() => {
    loadLogs();
  }, [loadLogs]);

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    setCorrelationId(searchInput);
  };

  const renderExceptionDetail = (detail: ExceptionDetail, level: number = 0) => (
    <div className={`mt-4 ${level > 0 ? 'pl-4 border-l-2 border-rose-200' : ''}`} key={level}>
      <h4 className="font-bold text-gray-800 text-sm mb-1">{level === 0 ? 'INNER EXCEPTION' : 'NESTED INNER EXCEPTION'}</h4>
      <div className="bg-gray-50 rounded-md p-3 border border-gray-200">
        <div className="mb-2"><span className="font-semibold text-xs text-gray-500 uppercase">Exception Type:</span> <span className="text-rose-700 font-mono text-xs">{detail.exceptionType}</span></div>
        <div className="mb-2"><span className="font-semibold text-xs text-gray-500 uppercase">Message:</span> <div className="text-gray-800 text-sm mt-1 whitespace-pre-wrap">{detail.message}</div></div>
        <div>
          <span className="font-semibold text-xs text-gray-500 uppercase">Stack Trace:</span>
          <pre className="mt-1 p-2 bg-gray-900 text-gray-100 rounded overflow-x-auto text-xs whitespace-pre-wrap">
            {detail.stackTrace || 'No stack trace available.'}
          </pre>
        </div>
      </div>
      {detail.innerException && renderExceptionDetail(detail.innerException, level + 1)}
    </div>
  );

  return (
    <AppShell>
      <nav aria-label="Log views" className="mb-4 flex gap-4 text-sm">
        <NavLink className={({ isActive }) => isActive ? 'font-bold text-emerald-800' : 'underline'} to="/platform/audit-logs">Audit Logs</NavLink>
        <NavLink className={({ isActive }) => isActive ? 'font-bold text-emerald-800' : 'underline'} to="/platform/exception-logs">Exception Logs</NavLink>
      </nav>
      <div className="space-y-6">
        <div>
          <h1 className="text-3xl font-bold text-gray-900">Exception Logs</h1>
          <p className="text-gray-500 mt-1">Platform technical diagnostics and errors.</p>
        </div>

        <Card className="shadow-lg border-0 bg-white/50 backdrop-blur-sm">
          <CardHeader className="pb-2 border-b border-gray-100 flex flex-row items-center justify-between">
            <CardTitle className="text-gray-700 flex items-center gap-2 text-lg">
              <ServerCrash className="w-5 h-5 text-rose-500" />
              Technical Exceptions
            </CardTitle>
            
            <form onSubmit={handleSearch} className="flex items-center gap-2">
              <div className="relative">
                <Search className="w-4 h-4 text-gray-400 absolute left-3 top-1/2 transform -translate-y-1/2" />
                <input 
                  type="text" 
                  placeholder="Filter by Correlation ID"
                  value={searchInput}
                  onChange={e => setSearchInput(e.target.value)}
                  className="pl-9 pr-4 py-1.5 text-sm border border-gray-200 rounded-md focus:outline-none focus:ring-2 focus:ring-indigo-500 w-64"
                />
              </div>
              <button type="submit" className="bg-indigo-50 text-indigo-700 px-3 py-1.5 rounded-md text-sm font-semibold hover:bg-indigo-100">
                Search
              </button>
              <button type="button" onClick={loadLogs} className="text-indigo-600 hover:text-indigo-800 text-sm font-semibold ml-2">
                Refresh
              </button>
            </form>
          </CardHeader>
          <CardContent className="p-0">
            {loading && logs.length === 0 ? (
              <div className="p-8 text-center text-gray-500 font-bold">Loading exception logs...</div>
            ) : error ? (
              <div className="p-12 text-center">
                <AlertTriangle className="w-12 h-12 mx-auto text-orange-400 mb-4" />
                <h3 className="text-lg font-bold text-gray-700">{error}</h3>
                <p className="text-gray-500 text-sm mt-2">Centralized logging may be pending AWS deployment configuration.</p>
              </div>
            ) : logs.length === 0 ? (
              <div className="p-12 text-center text-gray-500">
                <ServerCrash className="w-12 h-12 mx-auto text-gray-300 mb-4" />
                <h3 className="text-lg font-bold text-gray-700">No exceptions found</h3>
                <p>No matching technical logs available.</p>
              </div>
            ) : (
              <div className="overflow-x-auto">
                <table className="w-full text-sm text-left">
                  <thead className="bg-gray-50 text-gray-500 uppercase text-xs font-bold border-b border-gray-200">
                    <tr>
                      <th className="px-6 py-4">Timestamp (UTC)</th>
                      <th className="px-6 py-4">Correlation / Request</th>
                      <th className="px-6 py-4">Exception Type</th>
                      <th className="px-6 py-4">Message</th>
                      <th className="px-6 py-4">Action</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-gray-100 bg-white">
                    {logs.map((log, index) => (
                      <tr key={index} className="hover:bg-gray-50 transition-colors">
                        <td className="px-6 py-4 whitespace-nowrap text-gray-500 font-mono text-xs">
                          {new Date(log.timestampUtc).toLocaleString()}
                        </td>
                        <td className="px-6 py-4">
                          <div className="font-mono text-xs text-indigo-600 mb-1">{log.correlationId || '-'}</div>
                          <div className="text-xs text-gray-500 font-mono">
                            {log.httpMethod} {log.requestPath} {log.statusCode ? `(${log.statusCode})` : ''}
                          </div>
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap">
                          <span className="font-semibold text-rose-700 bg-rose-50 px-2 py-1 rounded border border-rose-100 text-xs">
                            {log.exceptionType || log.exceptionDetail?.exceptionType || 'Unknown'}
                          </span>
                        </td>
                        <td className="px-6 py-4 text-gray-600 text-xs truncate max-w-xs">
                          {log.exceptionDetail?.message || log.message}
                        </td>
                        <td className="px-6 py-4 whitespace-nowrap">
                           <button onClick={() => setSelectedLog(log)} className="text-indigo-600 hover:text-indigo-900 text-xs font-semibold underline">
                             View Details
                           </button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
            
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

      {selectedLog && (
        <div className="fixed inset-0 z-50 flex items-center justify-center p-4 bg-gray-900/60 backdrop-blur-sm overflow-y-auto">
          <div className="bg-white rounded-xl shadow-2xl w-full max-w-4xl max-h-[90vh] flex flex-col my-auto">
            <div className="px-6 py-4 border-b border-gray-100 flex justify-between items-center bg-gray-50 rounded-t-xl sticky top-0 z-10">
              <h2 className="text-lg font-bold text-gray-800 flex items-center gap-2">
                <ServerCrash className="w-5 h-5 text-rose-500" />
                Exception Details
              </h2>
              <button onClick={() => setSelectedLog(null)} className="text-gray-400 hover:text-gray-700 bg-white rounded-full p-1 border shadow-sm">
                <X className="w-5 h-5" />
              </button>
            </div>
            
            <div className="p-6 overflow-y-auto">
              <div className="grid grid-cols-2 gap-4 mb-6 bg-gray-50 p-4 rounded-lg border border-gray-200 text-sm">
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Timestamp:</span> <span className="font-mono ml-2">{new Date(selectedLog.timestampUtc).toLocaleString()}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Correlation ID:</span> <span className="font-mono text-indigo-600 ml-2">{selectedLog.correlationId || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Exception Type:</span> <span className="font-mono text-rose-600 ml-2">{selectedLog.exceptionType || selectedLog.exceptionDetail?.exceptionType || 'Unknown'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Status Code:</span> <span className="font-mono ml-2">{selectedLog.statusCode || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">HTTP Method:</span> <span className="font-mono ml-2">{selectedLog.httpMethod || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Request Path:</span> <span className="font-mono ml-2">{selectedLog.requestPath || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">User ID:</span> <span className="font-mono ml-2">{selectedLog.userId || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Role:</span> <span className="font-mono ml-2">{selectedLog.role || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Restaurant ID:</span> <span className="font-mono ml-2">{selectedLog.restaurantId || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Trace ID:</span> <span className="font-mono ml-2">{selectedLog.traceId || '-'}</span></div>
                <div><span className="text-gray-500 font-semibold uppercase text-xs">Environment:</span> <span className="font-mono ml-2">{selectedLog.environment || '-'}</span></div>
              </div>

              <div className="mb-6">
                <h3 className="text-sm font-bold text-gray-800 uppercase mb-2 border-b pb-1">Message</h3>
                <div className="text-gray-800 bg-rose-50 border border-rose-100 p-3 rounded-md whitespace-pre-wrap text-sm">
                  {selectedLog.exceptionDetail?.message || selectedLog.message}
                </div>
              </div>

              {selectedLog.exceptionDetail?.stackTrace && (
                <div className="mb-6">
                  <h3 className="text-sm font-bold text-gray-800 uppercase mb-2 border-b pb-1">Stack Trace</h3>
                  <pre className="p-4 bg-gray-900 text-gray-100 rounded-md overflow-x-auto text-xs whitespace-pre-wrap leading-relaxed shadow-inner">
                    {selectedLog.exceptionDetail.stackTrace}
                  </pre>
                </div>
              )}

              {selectedLog.exceptionDetail?.innerException && (
                <div className="mb-6">
                  <h3 className="text-sm font-bold text-gray-800 uppercase mb-2 border-b pb-1">Inner Exceptions</h3>
                  {renderExceptionDetail(selectedLog.exceptionDetail.innerException)}
                </div>
              )}
            </div>
          </div>
        </div>
      )}
    </AppShell>
  );
};

