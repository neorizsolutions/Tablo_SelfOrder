import React, { useEffect, useState } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardContent, CardHeader, CardTitle } from '../../../components/ui/Card';
import { AlertTriangle, ServerCrash, Search } from 'lucide-react';
import { fetchExceptionLogs, type ExceptionLogResponse } from '../../../services/api';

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

  useEffect(() => {
    loadLogs();
  }, [page, correlationId]);

  const loadLogs = async () => {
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
  };

  const handleSearch = (e: React.FormEvent) => {
    e.preventDefault();
    setPage(1);
    setCorrelationId(searchInput);
  };

  return (
    <AppShell>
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
                            {log.exceptionType || 'Unknown'}
                          </span>
                        </td>
                        <td className="px-6 py-4 text-gray-600 text-xs">
                          {log.message}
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
    </AppShell>
  );
};
