import React, { useState, useEffect, useRef } from 'react';
import { Html5Qrcode } from 'html5-qrcode';
import { AppShell } from '../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardContent } from '../../components/ui/Card';
import { Badge } from '../../components/ui/Badge';
import { collectionApi } from '../../services/api/collectionApi';
import type { BarcodeOrderResponse } from '../../services/api/collectionApi';
import {
  Scan,
  Keyboard,
  AlertTriangle,
  Loader2,
  Printer,
  CheckCircle
} from 'lucide-react';

export const ScannerPage: React.FC = () => {
  // Order validation state
  const [token, setToken] = useState('');
  const [validating, setValidating] = useState(false);
  const [scannedOrder, setScannedOrder] = useState<BarcodeOrderResponse | null>(null);
  const [error, setError] = useState<string | null>(null);

  // Deep Diagnostic & Camera state
  const [devices, setDevices] = useState<MediaDeviceInfo[]>([]);
  const [selectedDeviceId, setSelectedDeviceId] = useState<string>('');
  const [cameraPermission, setCameraPermission] = useState<string>('Unknown');
  const [cameraError, setCameraError] = useState<string | null>(null);
  
  // mode: 'idle' = no camera, 'qr' = html5-qrcode active
  const [mode, setMode] = useState<'idle' | 'qr'>('idle');

  const streamRef = useRef<MediaStream | null>(null);
  const html5QrCodeRef = useRef<Html5Qrcode | null>(null);
  const manualInputRef = useRef<HTMLInputElement | null>(null);

  // Clean up all streams and scanners on unmount
  useEffect(() => {
    return () => {
      stopRawCamera();
      stopQrScanner();
    };
  }, []);

  const getDevices = async () => {
    try {
      const allDevices = await navigator.mediaDevices.enumerateDevices();
      const videoDevices = allDevices.filter(d => d.kind === 'videoinput');
      setDevices(videoDevices);
      return videoDevices;
    } catch (err) { console.error(err);
      return [];
    }
  };

  const stopRawCamera = () => {
    if (streamRef.current) {
      streamRef.current.getTracks().forEach(track => track.stop());
      streamRef.current = null;
    }
  };

  const stopQrScanner = async () => {
    if (html5QrCodeRef.current) {
      if (html5QrCodeRef.current.isScanning) {
        try {
          await html5QrCodeRef.current.stop();
        } catch (err) { console.error(err);
          // Ignore stop errors if the scanner is already stopped or fails to stop cleanly
        }
      }
      try {
        html5QrCodeRef.current.clear();
      } catch (err) { console.error(err);
         // ignore clear errors
      }
      html5QrCodeRef.current = null;
    }
  };

  const stopAll = () => {
    stopRawCamera();
    stopQrScanner();
    setMode('idle');
  };

  const handleCameraError = (err: any) => {
    setCameraPermission('Denied / Error');
    if (err.name === 'NotAllowedError' || err.name === 'SecurityError') {
      setCameraError("Camera permission denied. Please allow camera access for this site in Chrome, and check Windows Privacy Settings -> Camera.");
    } else if (err.name === 'NotReadableError') {
      setCameraError("Camera is already being used by another application (e.g. Teams, Zoom, or another browser tab).");
    } else if (err.name === 'NotFoundError') {
      setCameraError("No camera device found.");
    } else {
      setCameraError(`Camera error: ${err.name} - ${err.message}`);
    }
  };

  // 1. Initial Permission Request & Enumeration
  const requestPermissionAndEnumerate = async () => {
    stopAll();
    setCameraError(null);
    try {
      // Temporarily request any video to trigger browser prompt
      const tempStream = await navigator.mediaDevices.getUserMedia({ video: true, audio: false });
      tempStream.getTracks().forEach(t => t.stop()); // Immediately stop it
      setCameraPermission('Granted');
      
      const vDevices = await getDevices();
      if (vDevices.length > 0) {
        if (!selectedDeviceId) {
           setSelectedDeviceId(vDevices[0].deviceId);
        }
      } else {
        setCameraError("Permission granted, but no videoinput devices found.");
      }
    } catch (err: any) {
      handleCameraError(err);
    }
  };

  // 2. Start the actual QR Scanner library strictly on the selected device
  const startQrMode = async () => {
    if (!selectedDeviceId) {
      setCameraError("Please select a camera device first.");
      return;
    }
    
    stopAll();
    setMode('qr');
    setCameraError(null);
    setScannedOrder(null);
    setToken('');

    // Small delay to ensure the DOM is completely ready for the reader div
    setTimeout(() => {
      try {
        const qrCode = new Html5Qrcode("qr-reader");
        html5QrCodeRef.current = qrCode;
        
        qrCode.start(
          selectedDeviceId, // MUST pass exact device ID, NOT facingMode constraints
          {
            fps: 10,
            qrbox: { width: 250, height: 250 },
          },
          (decodedText) => {
            handleScanSuccess(decodedText);
          },
          () => {
            // ignore verbose scanning errors
          }
        ).catch(err => {
          handleCameraError(err);
          setMode('idle');
        });
      } catch (err: any) {
        handleCameraError(err);
        setMode('idle');
      }
    }, 50);
  };

  const handleScanSuccess = async (decodedToken: string) => {
    await stopQrScanner();
    setMode('idle');
    setToken(decodedToken);
    runValidation(decodedToken);
  };

  const runValidation = async (tokenToValidate: string) => {
    if (!tokenToValidate.trim()) return;
    setValidating(true);
    setError(null);

    const res = await collectionApi.getOrderByBarcode(tokenToValidate.trim());
    setValidating(false);

    if (res.succeeded && res.data) {
      setScannedOrder(res.data);
    } else {
      setError(res.message ?? "ORDER NOT FOUND. This barcode is invalid or unpaid.");
      setScannedOrder(null);
    }
  };

  const handleProcessBill = async () => {
    if (!token) return;
    setValidating(true);
    setError(null);

    const res = await collectionApi.processOrderByBarcode(token);
    setValidating(false);

    if (res.succeeded && res.data) {
      setScannedOrder(res.data);
    } else {
      // Don't show a red error if it's just already processed, simply refresh the state
      if (res.message?.toLowerCase().includes("already processed") || !res.succeeded) {
        if (!res.message?.toLowerCase().includes("already processed")) {
          setError(res.message ?? "Failed to process bill.");
        }
        // Re-run validation to get the processed state if it failed due to being already processed
        runValidation(token);
      }
    }
  };

  const handleManualSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    runValidation(token);
  };

  const resetScanner = () => {
    setToken('');
    setScannedOrder(null);
    setError(null);
    stopAll();
  };

  const handlePrint = () => {
    window.print();
  };

  return (
    <AppShell title="Collection Scanner">
      <style type="text/css" media="print">
        {`
          @page { margin: 0; size: auto; }
          body * { visibility: hidden; }
          #receipt-container, #receipt-container * { visibility: visible; }
          #receipt-container { 
            position: absolute; left: 0; top: 0; width: 100%; margin: 0; padding: 15px; 
            background: white !important; color: black !important; font-family: monospace;
          }
          .receipt-border { border-bottom: 1px dashed black !important; border-top: 1px dashed black !important; }
          .receipt-line { border-bottom: 1px dashed black !important; }
          .no-print { display: none !important; }
        `}
      </style>
      <div className="space-y-6 max-w-2xl mx-auto">
        {/* Header Block */}
        <div className="bg-gradient-to-r from-green-50 to-white border border-gray-200 rounded-2xl p-6 flex items-center justify-between gap-4 print:hidden">
          <div>
            <div className="flex items-center gap-2 mb-1.5">
              <Badge variant="amber" size="sm">Fulfillment</Badge>
              <span className="text-xs text-gray-500 font-mono uppercase tracking-wider">Order Scanner</span>
            </div>
            <h1 className="text-xl sm:text-2xl font-extrabold text-gray-900 tracking-tight">
              Order Barcode Scanner
            </h1>
            <p className="text-xs text-gray-500 mt-0.5">
              Select your camera below to start scanning.
            </p>
          </div>
          <div className="p-3 bg-gray-50 rounded-xl border border-gray-200 text-green-600 shrink-0">
            <Scan className="w-6 h-6 animate-pulse" />
          </div>
        </div>

        {error && (
          <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 px-4 py-3.5 rounded-xl text-sm flex items-start gap-2.5 print:hidden">
            <AlertTriangle className="w-5 h-5 shrink-0 mt-0.5" />
            <div className="flex-1">
              <p className="font-semibold">Scan Error</p>
              <p className="text-xs mt-0.5">{error}</p>
            </div>
            <button onClick={() => setError(null)} className="text-xs text-gray-500 hover:text-gray-900">Dismiss</button>
          </div>
        )}

        {/* Validation Details Card */}
        {scannedOrder && (
          <div id="receipt-container" className="bg-gray-50 rounded-xl border border-green-200 p-6 md:p-8 backdrop-blur-md">
            <div className="text-center mb-6">
              {scannedOrder.restaurantLogoUrl && (
                <div className="flex justify-center mb-4">
                  <img src={scannedOrder.restaurantLogoUrl} alt="Restaurant Logo" className="h-16 object-contain" />
                </div>
              )}
              <h2 className="text-xl font-bold uppercase tracking-widest text-gray-900 receipt-text">
                {scannedOrder.restaurantName || "RESTAURANT"}
              </h2>
              {scannedOrder.restaurantAddress && (
                <p className="text-xs text-gray-600 receipt-text mt-1 whitespace-pre-wrap">{scannedOrder.restaurantAddress}</p>
              )}
              {scannedOrder.restaurantPhone && (
                <p className="text-xs text-gray-600 receipt-text mt-1">{scannedOrder.restaurantPhone}</p>
              )}
              <h3 className="text-lg font-semibold mt-4 receipt-text">PAID BILL</h3>
              {scannedOrder.billProcessed && (
                <div className="mt-2 inline-block bg-white border border-gray-300 text-gray-700 px-3 py-1.5 rounded-lg text-xs font-bold receipt-text no-print">
                  ✓ PROCESSED
                </div>
              )}
              <p className="text-xs text-gray-500 receipt-text mt-2">Order #{scannedOrder.orderNumber}</p>
              <p className="text-xs text-gray-500 receipt-text">Date: {new Date(scannedOrder.createdAtUtc).toLocaleString()}</p>
            </div>

            <div className="receipt-border py-4 mb-4 border-y border-gray-200">
              <p className="text-xs font-semibold uppercase text-gray-400 receipt-text mb-2">Customer Details</p>
              <div className="text-sm font-medium text-gray-900 receipt-text">
                <p>Name: {scannedOrder.customerName || 'N/A'}</p>
                <p>Phone: {scannedOrder.customerPhone || 'N/A'}</p>
              </div>
            </div>

            <div className="mb-4">
              <div className="flex justify-between text-xs font-semibold uppercase text-gray-400 receipt-text mb-2">
                <span>Item</span>
                <span>Amount</span>
              </div>
              <div className="space-y-3">
                {scannedOrder.items.map((item, idx) => {
                  let modifiers: any[] = [];
                  if (item.selectedModifiersJson) {
                    try {
                      modifiers = JSON.parse(item.selectedModifiersJson);
                    } catch (e) {
                      // ignore parse errors
                    }
                  }

                  return (
                    <div key={idx} className="text-sm receipt-text">
                      <div className="flex justify-between font-medium text-gray-900 receipt-text">
                        <span>{item.itemName} x{item.quantity}</span>
                        <span>₹{item.lineTotal.toFixed(2)}</span>
                      </div>
                      {modifiers.map((mod: any, i: number) => (
                        <div key={i} className="flex justify-between text-xs text-gray-500 receipt-text pl-4 mt-0.5">
                          <span>+ {mod.Name}</span>
                          <span>₹{(mod.Price * item.quantity).toFixed(2)}</span>
                        </div>
                      ))}
                    </div>
                  );
                })}
              </div>
            </div>

            <div className="receipt-border py-4 mb-6 border-y border-gray-200 space-y-2">
              <div className="flex justify-between text-sm receipt-text text-gray-700">
                <span>Subtotal</span>
                <span>₹{scannedOrder.subtotal?.toFixed(2) || '0.00'}</span>
              </div>
              <div className="flex justify-between text-sm receipt-text text-gray-700">
                <span>GST / Tax</span>
                <span>₹{scannedOrder.tax?.toFixed(2) || '0.00'}</span>
              </div>
              {scannedOrder.discount > 0 && (
                <div className="flex justify-between text-sm receipt-text text-emerald-400">
                  <span>Discount</span>
                  <span>-₹{scannedOrder.discount.toFixed(2)}</span>
                </div>
              )}
            </div>

            <div className="flex justify-between text-lg font-bold text-gray-900 receipt-text mb-6">
              <span>TOTAL PAID</span>
              <span>₹{scannedOrder.total.toFixed(2)}</span>
            </div>

            <div className="text-center mb-8">
              <p className="text-sm font-bold uppercase receipt-text">Payment Status: {scannedOrder.paymentStatus}</p>
              
              {!scannedOrder.billProcessed ? (
                <div className="mt-4 p-3 bg-sky-500/10 border border-sky-500/20 rounded-xl no-print">
                  <p className="text-sm font-bold text-sky-400 uppercase">READY FOR PROCESSING</p>
                </div>
              ) : (
                <div className="mt-4 p-4 bg-emerald-500/10 border border-emerald-500/20 rounded-xl text-emerald-400 no-print">
                  <p className="text-sm font-bold uppercase tracking-wide">✓ BILL ALREADY PROCESSED</p>
                  <p className="text-xs mt-1 font-medium">Processed at: {scannedOrder.billProcessedAtUtc ? new Date(scannedOrder.billProcessedAtUtc).toLocaleString() : 'N/A'}</p>
                </div>
              )}
              
              <p className="text-xs text-gray-500 mt-4 receipt-text">Thank you!</p>
            </div>

            {/* Actions (Hidden in Print) */}
            <div className="flex flex-col gap-3 pt-2 no-print border-t border-gray-200 mt-6 pt-6">
              {!scannedOrder.billProcessed && (
                <button
                  onClick={handleProcessBill}
                  disabled={validating}
                  className="w-full px-4 py-3.5 bg-emerald-600 hover:bg-emerald-500 text-white font-bold rounded-xl text-sm flex items-center justify-center gap-2 transition-all shadow-lg shadow-emerald-600/20"
                >
                  {validating ? <Loader2 className="w-4 h-4 animate-spin" /> : <CheckCircle className="w-4 h-4" />} 
                  PROCESS BILL
                </button>
              )}

              <div className="flex gap-3">
                <button
                  onClick={handlePrint}
                  className="flex-1 px-4 py-3 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-700 hover:to-green-800 text-white font-bold rounded-xl text-sm flex items-center justify-center gap-2 transition-all shadow-lg shadow-green-500/10"
                >
                  <Printer className="w-4 h-4" /> Print Bill
                </button>
                <button
                  onClick={resetScanner}
                  className="flex-1 px-4 py-3 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-700 font-semibold rounded-xl text-sm flex items-center justify-center gap-2 transition-all"
                >
                  <Scan className="w-4 h-4" /> Scan Another
                </button>
              </div>
            </div>
          </div>
        )}

        {/* Diagnostics & Scanner Tools */}
        {!scannedOrder && (
          <div className="grid grid-cols-1 gap-6 print:hidden">
            
            {/* Camera Setup & Scanner */}
            <Card className="bg-gray-50 border-gray-200">
              <CardHeader className="pb-3 border-b border-gray-200">
                <div className="flex items-center gap-2 text-green-600">
                  <Scan className="w-4 h-4" />
                  <CardTitle className="text-sm">QR Code Scanner</CardTitle>
                </div>
              </CardHeader>
              <CardContent className="pt-6 space-y-4">
                {/* 1. Request Permission */}
                <div className="flex items-center justify-between gap-4">
                  <button 
                    onClick={requestPermissionAndEnumerate}
                    className="px-4 py-2 bg-white border border-gray-200 hover:bg-gray-100 text-xs font-semibold rounded-lg text-gray-900 transition-colors"
                  >
                    1. Enumerate Devices
                  </button>
                  <div className="text-[11px] font-mono text-gray-500">
                    Perm: <span className={cameraPermission === 'Granted' ? 'text-emerald-400' : 'text-gray-500'}>{cameraPermission}</span>
                  </div>
                </div>

                {/* 2. Device Selection */}
                {devices.length > 0 && (
                  <div className="flex flex-col gap-1.5">
                    <label className="text-[10px] uppercase font-bold text-gray-400">Select Camera</label>
                    <select 
                      value={selectedDeviceId}
                      onChange={(e) => {
                        setSelectedDeviceId(e.target.value);
                        stopAll();
                      }}
                      className="w-full bg-white border border-gray-300 text-gray-900 text-sm rounded-lg p-2 focus:ring-1 focus:ring-green-500 outline-none"
                    >
                      {devices.map((d, i) => (
                        <option key={d.deviceId} value={d.deviceId}>
                          {d.label || `Camera ${i + 1} (${d.deviceId.substring(0,8)}...)`}
                        </option>
                      ))}
                    </select>
                  </div>
                )}

                {/* Camera Errors */}
                {cameraError && (
                   <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-3 rounded-lg text-xs flex gap-2 items-start">
                     <AlertTriangle className="w-4 h-4 shrink-0" />
                     <span>{cameraError}</span>
                   </div>
                )}

                {/* Actual QR Scanner Mode */}
                {mode === 'qr' ? (
                  <div className="flex flex-col items-center">
                    <div className="w-full flex justify-between items-center mb-3">
                       <span className="text-xs font-bold text-gray-500 uppercase tracking-wider">QR Scanner Active</span>
                       <button onClick={stopAll} className="text-xs text-rose-400 font-bold hover:text-rose-300">Cancel</button>
                    </div>
                    {/* HTML5 QrCode attaches to this div */}
                    <div id="qr-reader" className="w-full max-w-sm rounded-xl overflow-hidden bg-black border-2 border-green-400 shadow-lg shadow-green-500/10" />
                  </div>
                ) : (
                  <button
                    onClick={startQrMode}
                    className="w-full mt-4 py-4 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-700 hover:to-green-800 text-white font-black rounded-xl text-sm flex items-center justify-center gap-2 transition-all shadow-lg shadow-green-500/20"
                  >
                    2. Start QR Scanner
                  </button>
                )}
              </CardContent>
            </Card>

            {/* Manual Token Entry Form */}
            <Card className="bg-gray-50 border-gray-200">
              <CardContent className="pt-6">
                <form onSubmit={handleManualSubmit} className="space-y-4">
                  <div className="flex flex-col gap-2">
                    <label htmlFor="token" className="text-[11px] font-bold text-gray-400 uppercase tracking-wider flex items-center gap-1.5">
                      <Keyboard className="w-3.5 h-3.5 text-gray-500" />
                      Manual Token / Scanned Barcode Input
                    </label>
                    <div className="relative">
                      <input
                        ref={manualInputRef}
                        type="text"
                        id="token"
                        value={token}
                        onChange={(e) => setToken(e.target.value)}
                        placeholder="Enter collection token manually..."
                        className="w-full px-4 py-3 bg-gray-50 border border-gray-200 focus:border-green-600 focus:ring-1 focus:ring-green-500/30 rounded-xl text-sm font-semibold text-gray-900 placeholder:text-slate-600 transition-colors"
                        disabled={validating}
                      />
                      {validating && (
                        <div className="absolute right-3.5 top-3.5 text-green-600">
                          <Loader2 className="w-4 h-4 animate-spin" />
                        </div>
                      )}
                    </div>
                  </div>
                  <button
                    type="submit"
                    disabled={!token.trim() || validating}
                    className="w-full py-3 bg-white hover:bg-gray-100 border border-gray-200 hover:border-gray-300 text-gray-900 font-semibold rounded-xl text-sm transition-all disabled:opacity-50 disabled:cursor-not-allowed"
                  >
                    Validate Token
                  </button>
                </form>
              </CardContent>
            </Card>
          </div>
        )}
      </div>
    </AppShell>
  );
};
