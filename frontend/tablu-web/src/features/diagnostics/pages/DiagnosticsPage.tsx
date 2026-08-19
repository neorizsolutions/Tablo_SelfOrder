import React, { useState, useEffect, useRef } from 'react';
import { Cpu, Server, Database, Terminal, RefreshCw, AlertTriangle, CheckCircle2, FileCode2 } from 'lucide-react';
import { fetchHealth, fetchDbHealth, fetchMockError } from '../../../services/api';
import { AppShell } from '../../../components/layout/AppShell';

interface LogMessage {
  time: string;
  type: 'info' | 'error' | 'warn';
  text: string;
}

export const DiagnosticsPage: React.FC = () => {
  const [apiStatus, setApiStatus] = useState<'loading' | 'healthy' | 'unhealthy'>('loading');
  const [apiMessage, setApiMessage] = useState<string>('Initializing health check...');
  const [dbStatus, setDbStatus] = useState<'loading' | 'healthy' | 'unhealthy'>('loading');
  const [dbMessage, setDbMessage] = useState<string>('Initializing database check...');
  const [isRefreshing, setIsRefreshing] = useState<boolean>(false);
  const [logs, setLogs] = useState<LogMessage[]>([]);
  const consoleBottomRef = useRef<HTMLDivElement>(null);

  const addLog = (type: 'info' | 'error' | 'warn', text: string) => {
    const time = new Date().toLocaleTimeString();
    setLogs(prev => [...prev, { time, type, text }]);
  };

  const runDiagnostics = async () => {
    setIsRefreshing(true);
    addLog('info', 'Starting project foundation diagnostics...');
    setApiStatus('loading');
    addLog('info', 'Checking API availability at "/api/v1/health"...');
    const apiRes = await fetchHealth();
    if (apiRes.succeeded) {
      setApiStatus('healthy');
      setApiMessage(apiRes.message || 'API is online.');
      addLog('info', `API check passed: ${apiRes.message || 'Status Healthy'}`);
    } else {
      setApiStatus('unhealthy');
      setApiMessage(apiRes.message || 'Failed to connect to API.');
      addLog('error', `API check failed: ${apiRes.message || 'Connection refused'}`);
    }
    setDbStatus('loading');
    addLog('info', 'Checking PostgreSQL connectivity via API at "/api/v1/health/db"...');
    const dbRes = await fetchDbHealth();
    if (dbRes.succeeded) {
      setDbStatus('healthy');
      setDbMessage(dbRes.message || 'Database connection successful.');
      addLog('info', `Database check passed: ${dbRes.message || 'Connected'}`);
    } else {
      setDbStatus('unhealthy');
      setDbMessage(dbRes.message || 'Failed to connect to PostgreSQL.');
      addLog('error', `Database check failed: ${dbRes.message || 'CanConnectAsync returned false'}`);
    }
    setIsRefreshing(false);
    addLog('info', 'Diagnostics run completed.');
  };

  const triggerException = async () => {
    addLog('warn', 'Sending request to "/api/v1/health/error" to trigger mock exception...');
    const res = await fetchMockError();
    if (res.succeeded) {
      addLog('warn', `Unexpected success from error endpoint: ${JSON.stringify(res)}`);
    } else {
      addLog('error', `Global Exception Handler intercepted error: [Code: 400/500] - Response Message: "${res.message}"`);
      if (res.errors) {
        addLog('error', `Validation errors payload: ${JSON.stringify(res.errors)}`);
      }
    }
  };

  useEffect(() => {
    runDiagnostics();
  }, []);

  useEffect(() => {
    consoleBottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [logs]);

  return (
    <AppShell title="System Diagnostics">
      <div className="space-y-6">
        <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-4 bg-slate-900 border border-slate-800 p-6 rounded-xl">
          <div>
            <h1 className="text-xl font-bold text-slate-100">Tablu Platform Diagnostics</h1>
            <p className="text-xs text-slate-400 mt-1">Phase 0 — Project Foundation Runtime Checks</p>
          </div>
          <span className="px-3 py-1 bg-amber-500/10 border border-amber-500/20 text-amber-400 text-xs font-semibold rounded-full">
            Environment: Local Development
          </span>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex flex-col justify-between">
            <div>
              <div className="flex items-center gap-2 mb-3">
                <Cpu className="w-5 h-5 text-blue-400" />
                <h2 className="font-semibold text-slate-200">Architecture Spec</h2>
              </div>
              <p className="text-xs text-slate-400 mb-3">Enforced onion dependencies & design pattern foundation.</p>
              <div className="space-y-1.5 text-xs">
                <div className="flex justify-between py-1 border-b border-slate-800"><span className="text-slate-500">Pattern</span><span className="font-mono text-slate-300">Clean Arch / Onion</span></div>
                <div className="flex justify-between py-1 border-b border-slate-800"><span className="text-slate-500">Backend</span><span className="font-mono text-slate-300">ASP.NET Core .NET 8</span></div>
                <div className="flex justify-between py-1 border-b border-slate-800"><span className="text-slate-500">Database</span><span className="font-mono text-slate-300">PostgreSQL 17</span></div>
                <div className="flex justify-between py-1"><span className="text-slate-500">Frontend</span><span className="font-mono text-slate-300">React + TS (Vite)</span></div>
              </div>
            </div>
            <div className="mt-4 pt-3 border-t border-slate-800 flex items-center justify-between text-xs">
              <span className="text-slate-500">Compliance</span>
              <span className="text-emerald-400 font-semibold flex items-center gap-1"><CheckCircle2 className="w-3.5 h-3.5" /> Structured</span>
            </div>
          </div>

          <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex flex-col justify-between">
            <div>
              <div className="flex items-center gap-2 mb-3">
                <Server className="w-5 h-5 text-emerald-400" />
                <h2 className="font-semibold text-slate-200">API Host Diagnostics</h2>
              </div>
              <p className="text-xs text-slate-400 mb-2">Verifies Web API routing, versioning, and CORS.</p>
              <p className="text-[11px] text-slate-500 font-mono">Route: /api/v1/health</p>
              <p className="text-xs text-slate-300 italic mt-2">"{apiMessage}"</p>
            </div>
            <div className="mt-4 pt-3 border-t border-slate-800 flex items-center justify-between text-xs">
              <span className="text-slate-500">Host Status</span>
              <span className={`font-semibold capitalize ${apiStatus === 'healthy' ? 'text-emerald-400' : 'text-red-400'}`}>
                {apiStatus}
              </span>
            </div>
          </div>

          <div className="bg-slate-900 border border-slate-800 p-5 rounded-xl flex flex-col justify-between">
            <div>
              <div className="flex items-center gap-2 mb-3">
                <Database className="w-5 h-5 text-amber-400" />
                <h2 className="font-semibold text-slate-200">Database Diagnostics</h2>
              </div>
              <p className="text-xs text-slate-400 mb-2">Verifies EF Core 8 connectivity to PostgreSQL 17.</p>
              <p className="text-[11px] text-slate-500 font-mono">Route: /api/v1/health/db</p>
              <p className="text-xs text-slate-300 italic mt-2">"{dbMessage}"</p>
            </div>
            <div className="mt-4 pt-3 border-t border-slate-800 flex items-center justify-between text-xs">
              <span className="text-slate-500">DB Connection</span>
              <span className={`font-semibold capitalize ${dbStatus === 'healthy' ? 'text-emerald-400' : 'text-red-400'}`}>
                {dbStatus}
              </span>
            </div>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <button
            onClick={runDiagnostics}
            disabled={isRefreshing}
            className="px-4 py-2 bg-amber-500 hover:bg-amber-600 text-slate-950 font-semibold text-xs rounded-lg flex items-center gap-2 transition-colors disabled:opacity-50"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${isRefreshing ? 'animate-spin' : ''}`} />
            {isRefreshing ? 'Running Diagnostics...' : 'Run Diagnostics'}
          </button>

          <button
            onClick={triggerException}
            className="px-4 py-2 bg-rose-500/10 border border-rose-500/30 hover:bg-rose-500/20 text-rose-400 font-semibold text-xs rounded-lg flex items-center gap-2 transition-colors"
          >
            <AlertTriangle className="w-3.5 h-3.5" />
            Trigger Global Exception
          </button>

          <a
            href="http://localhost:5130/swagger/index.html"
            target="_blank"
            rel="noopener noreferrer"
            className="px-4 py-2 bg-slate-800 hover:bg-slate-700 text-slate-300 font-semibold text-xs rounded-lg flex items-center gap-2 transition-colors border border-slate-700"
          >
            <FileCode2 className="w-3.5 h-3.5" />
            OpenAPI Specs (Swagger)
          </a>
        </div>

        <div className="bg-slate-950 border border-slate-800 rounded-xl overflow-hidden font-mono text-xs">
          <div className="bg-slate-900 px-4 py-2.5 border-b border-slate-800 flex items-center justify-between text-slate-400">
            <div className="flex items-center gap-2">
              <Terminal className="w-4 h-4 text-amber-400" />
              <span className="font-bold">RUNTIME LOG CONSOLE</span>
            </div>
            <span className="text-[10px] text-slate-500">REAL-TIME FEED</span>
          </div>
          <div className="p-4 space-y-1 max-h-64 overflow-y-auto">
            {logs.map((log, index) => (
              <div key={index} className="flex gap-2">
                <span className="text-slate-600">[{log.time}]</span>
                <span className={log.type === 'error' ? 'text-red-400' : log.type === 'warn' ? 'text-amber-400' : 'text-emerald-400'}>
                  {log.type.toUpperCase()}:
                </span>
                <span className="text-slate-300">{log.text}</span>
              </div>
            ))}
            <div ref={consoleBottomRef} />
          </div>
        </div>
      </div>
    </AppShell>
  );
};
