import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { useState, useEffect, useRef } from 'react';
import {
  Cpu, Server, Database, Terminal, RefreshCw, AlertTriangle, CheckCircle2, FileCode2
} from 'lucide-react';
import { fetchHealth, fetchDbHealth, fetchMockError } from './services/api';
import MenuPage from './features/customer/MenuPage';
import CheckoutPage from './features/customer/CheckoutPage';
import TrackOrderPage from './features/customer/TrackOrderPage';
import './App.css';

interface LogMessage {
  time: string;
  type: 'info' | 'error' | 'warn';
  text: string;
}

function DiagnosticsPage() {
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

  useEffect(() => { runDiagnostics(); }, []);

  useEffect(() => {
    consoleBottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [logs]);

  return (
    <div className="container">
      <header className="header">
        <div className="header-title">
          <h1>Tablu Platform</h1>
          <p>Phase 0 — Production-Ready Project Foundation</p>
        </div>
        <div className="badge">Environment: Local Development</div>
      </header>

      <div className="grid">
        <div className="card">
          <div>
            <div className="card-header">
              <Cpu className="icon" style={{ color: '#3b82f6' }} />
              <h2 className="card-title">Architecture Specification</h2>
            </div>
            <div className="card-content">
              <p style={{ margin: '0 0 1rem 0' }}>Enforced onion dependencies & design pattern foundation.</p>
              <div className="tech-spec">
                <div className="tech-item"><span className="tech-name">Pattern</span><span className="tech-val">Clean Architecture / Onion</span></div>
                <div className="tech-item"><span className="tech-name">Backend Framework</span><span className="tech-val">ASP.NET Core .NET 8</span></div>
                <div className="tech-item"><span className="tech-name">Database Engine</span><span className="tech-val">PostgreSQL 17</span></div>
                <div className="tech-item"><span className="tech-name">Frontend Library</span><span className="tech-val">React + TypeScript (Vite)</span></div>
              </div>
            </div>
          </div>
          <div className="status-row">
            <span style={{ fontSize: '0.85rem', color: '#64748b' }}>Design Compliance</span>
            <div className="status-indicator">
              <CheckCircle2 size={16} color="#10b981" />
              <span style={{ color: '#10b981' }}>Structured</span>
            </div>
          </div>
        </div>

        <div className="card">
          <div>
            <div className="card-header">
              <Server className="icon" style={{ color: '#10b981' }} />
              <h2 className="card-title">API Host Diagnostics</h2>
            </div>
            <div className="card-content">
              <p>Verifies the Web API host routing, Swagger/OpenAPI registry, API versioning middleware, and CORS.</p>
              <p style={{ fontSize: '0.85rem', color: '#64748b' }}>Route: <code>/api/v1/health</code></p>
              <p style={{ fontSize: '0.85rem', color: '#cbd5e1', fontStyle: 'italic' }}>"{apiMessage}"</p>
            </div>
          </div>
          <div className="status-row">
            <span style={{ fontSize: '0.85rem', color: '#64748b' }}>Host Status</span>
            <div className="status-indicator">
              <div className={`dot ${apiStatus}`} />
              <span style={{ textTransform: 'capitalize' }}>{apiStatus}</span>
            </div>
          </div>
        </div>

        <div className="card">
          <div>
            <div className="card-header">
              <Database className="icon" style={{ color: '#f59e0b' }} />
              <h2 className="card-title">Database Diagnostics</h2>
            </div>
            <div className="card-content">
              <p>Verifies EF Core 8 connectivity to PostgreSQL 17 database instance and applies initial migrations.</p>
              <p style={{ fontSize: '0.85rem', color: '#64748b' }}>Route: <code>/api/v1/health/db</code></p>
              <p style={{ fontSize: '0.85rem', color: '#cbd5e1', fontStyle: 'italic' }}>"{dbMessage}"</p>
            </div>
          </div>
          <div className="status-row">
            <span style={{ fontSize: '0.85rem', color: '#64748b' }}>DB Connection</span>
            <div className="status-indicator">
              <div className={`dot ${dbStatus}`} />
              <span style={{ textTransform: 'capitalize' }}>{dbStatus}</span>
            </div>
          </div>
        </div>
      </div>

      <div className="actions-bar">
        <button className="btn" onClick={runDiagnostics} disabled={isRefreshing}>
          <RefreshCw size={18} className={isRefreshing ? 'spin' : ''} />
          {isRefreshing ? 'Running Diagnostics...' : 'Run Diagnostics'}
        </button>
        <button className="btn btn-secondary btn-danger" onClick={triggerException}>
          <AlertTriangle size={18} />
          Trigger Global Exception
        </button>
        <a
          href="http://localhost:5130/swagger/index.html"
          target="_blank"
          rel="noopener noreferrer"
          className="btn btn-secondary"
          style={{ textDecoration: 'none' }}
        >
          <FileCode2 size={18} />
          View OpenAPI Docs (Swagger)
        </a>
      </div>

      <div className="console-card">
        <div className="console-header">
          <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
            <Terminal size={14} />
            <span>FOUNDATION RUNTIME LOGS</span>
          </div>
          <span>REAL-TIME DIAGNOSTICS</span>
        </div>
        <div className="console-logs">
          {logs.map((log, index) => (
            <div key={index} className="log-entry">
              <span className="log-time">[{log.time}]</span>
              <span className={`log-type ${log.type}`}>{log.type.toUpperCase()}:</span>
              <span className="log-text">{log.text}</span>
            </div>
          ))}
          <div ref={consoleBottomRef} />
        </div>
      </div>
    </div>
  );
}

function App() {
  return (
    <BrowserRouter>
      <Routes>
        {/* Customer public ordering flow */}
        <Route path="/menu/:qrToken" element={<MenuPage />} />
        <Route path="/order/checkout/:qrToken" element={<CheckoutPage />} />
        <Route path="/order/track/:publicOrderToken" element={<TrackOrderPage />} />

        {/* Staff / Foundation diagnostics (default) */}
        <Route path="*" element={<DiagnosticsPage />} />
      </Routes>
    </BrowserRouter>
  );
}

export default App;
