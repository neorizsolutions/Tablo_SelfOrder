import { RestaurantMenuTheme } from '../../platform/components/MenuThemeControls';
import React, { useState, useEffect } from 'react';
// Restaurant settings page for managing GST and QR token downloads
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { adminApi } from '../../../services/api/adminApi';
import type { RestaurantSettings } from '../../../services/api/adminApi';
import {
  Settings,
  QrCode,
  Printer,
  Save,
  RefreshCw,
  Info
} from 'lucide-react';
import QRCode from 'react-qr-code';

export const RestaurantSettingsPage: React.FC = () => {
  const [settings, setSettings] = useState<RestaurantSettings | null>(null);
  const [restaurantName, setRestaurantName] = useState<string>('');
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Form values
  const [currency, setCurrency] = useState('INR');
  const [timezone, setTimezone] = useState('UTC');
  const [orderingEnabled, setOrderingEnabled] = useState(true);
  const [taxEnabled, setTaxEnabled] = useState(false);
  const [taxRate, setTaxRate] = useState('0');
  const [serviceChargeEnabled, setServiceChargeEnabled] = useState(false);
  const [serviceChargeRate, setServiceChargeRate] = useState('0');

  // Razorpay credentials — write-only. Empty = preserve existing.
  const hasOnlineOrdering = settings?.enabledModules?.includes('OnlineOrdering') ?? false;
  const menuOnly = settings?.enabledModules?.includes('DigitalMenu') && !settings.enabledModules.some(module => ['OnlineOrdering', 'CounterBilling', 'Reports'].includes(module));

  const [paymentApiKey, setPaymentApiKey] = useState('');
  const [paymentApiSecret, setPaymentApiSecret] = useState('');
  const [paymentWebhookSecret, setPaymentWebhookSecret] = useState('');
  const [showPaymentFields, setShowPaymentFields] = useState(false);

  const loadSettings = React.useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const [settingsRes, profileRes] = await Promise.all([
        adminApi.getSettings(),
        adminApi.getProfile()
      ]);
      
      if (profileRes.succeeded && profileRes.data) {
        setRestaurantName(profileRes.data.name);
      }

      if (settingsRes.succeeded && settingsRes.data) {
        setSettings(settingsRes.data);
        setCurrency(settingsRes.data.currency);
        setTimezone(settingsRes.data.timezone);
        setOrderingEnabled(settingsRes.data.orderingEnabled);
        setTaxEnabled(settingsRes.data.taxEnabled);
        setTaxRate(settingsRes.data.taxRate.toString());
        setServiceChargeEnabled(settingsRes.data.serviceChargeEnabled);
        setServiceChargeRate(settingsRes.data.serviceChargeRate.toString());
      } else {
        setError(settingsRes.message ?? 'Failed to retrieve settings.');
      }
    } catch (err) { console.error(err);

      setError('An error occurred loading settings.');
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadSettings();
  }, [loadSettings]);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setSaving(true);
    setError(null);
    try {
      const res = await adminApi.updateSettings({
        currency,
        timezone,
        orderingEnabled,
        taxEnabled,
        taxRate: parseFloat(taxRate) || 0,
        serviceChargeEnabled,
        serviceChargeRate: parseFloat(serviceChargeRate) || 0,
        // Only include payment credentials if they were entered (write-only, preserve existing otherwise)
        ...(hasOnlineOrdering && paymentApiKey.trim() ? { paymentProvider: 'Razorpay', paymentApiKey: paymentApiKey.trim() } : {}),
        ...(hasOnlineOrdering && paymentApiSecret.trim() ? { paymentApiSecret: paymentApiSecret.trim() } : {}),
        ...(hasOnlineOrdering && paymentWebhookSecret.trim() ? { paymentWebhookSecret: paymentWebhookSecret.trim() } : {}),
      });

      if (res.succeeded && res.data) {
        alert('Settings updated successfully!');
        // Clear payment fields after save (they are write-only)
        setPaymentApiKey('');
        setPaymentApiSecret('');
        setPaymentWebhookSecret('');
        setShowPaymentFields(false);
        // Merge QrToken back in
        setSettings({ ...res.data, qrToken: settings?.qrToken });
      } else {
        setError(res.message ?? 'Failed to update settings.');
      }
    } catch (err) { console.error(err);

      setError('Failed to update settings.');
    } finally {
      setSaving(false);
    }
  };

  // Construct ordering link
  const menuLink = settings?.qrToken
    ? `${window.location.origin}/menu/${settings.qrToken}`
    : '';

  return (
    <AppShell title="Restaurant Configurations">
      <div className="space-y-6">
        {loading ? (
          <div className="text-center py-12 text-gray-400 text-sm print:hidden">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-green-600" />
            Loading restaurant details...
          </div>
        ) : (
          <>
          {/* Main content - hidden when printing */}
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6 select-none print:hidden">
            {/* Form column */}
            <div className="lg:col-span-2">
              <RestaurantMenuTheme />
              <form onSubmit={handleSubmit}>
                <Card className="bg-gray-50 border-gray-200">
                  <CardHeader className="border-b border-gray-200 pb-3">
                    <CardTitle className="text-base flex items-center gap-2">
                      <Settings className="w-5 h-5 text-green-600" /> {menuOnly ? "Digital Menu settings" : "General Settings"}
                    </CardTitle>
                    <CardDescription>{menuOnly ? "Customize your guest menu." : "Configure localization rules, taxes, and service fees"}</CardDescription>
                  </CardHeader>
                  <CardContent className="py-5 space-y-5">
                    {error && (
                      <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-3.5 rounded-xl text-xs">
                        {error}
                      </div>
                    )}

                    {!menuOnly && <>
                    {/* Localization settings */}
                    <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                      <div className="space-y-1">
                        <label className="text-[10px] uppercase font-bold text-gray-400">Base Currency</label>
                        <input
                          type="text"
                          required
                          value={currency}
                          onChange={e => setCurrency(e.target.value)}
                          className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                        />
                      </div>
                      <div className="space-y-1">
                        <label className="text-[10px] uppercase font-bold text-gray-400">Business Timezone</label>
                        <input
                          type="text"
                          required
                          value={timezone}
                          onChange={e => setTimezone(e.target.value)}
                          className="w-full p-2.5 bg-gray-50 text-gray-900 text-sm border border-gray-200 rounded-xl focus:outline-none focus:border-green-600"
                        />
                      </div>
                    </div>

                    {/* Toggle Settings */}
                    <div className="divide-y divide-slate-800/60 pt-2">
                      {/* Ordering Toggle */}
                      <div className="flex justify-between items-center py-3">
                        <div>
                          <span className="text-xs font-semibold text-gray-900 block">Self-Service Guest Ordering</span>
                          <span className="text-[10px] text-gray-400">Toggle whether customer QR links allow checkouts</span>
                        </div>
                        <input
                          type="checkbox"
                          checked={orderingEnabled}
                          onChange={e => setOrderingEnabled(e.target.checked)}
                          className="w-9 h-5 rounded-full bg-gray-100 checked:bg-green-600 cursor-pointer appearance-none relative before:content-[''] before:absolute before:w-4 before:h-4 before:rounded-full before:bg-slate-100 before:top-0.5 before:left-0.5 before:transition-all checked:before:translate-x-4"
                        />
                      </div>

                      {/* Tax Settings */}
                      <div className="py-3.5 space-y-3">
                        <div className="flex justify-between items-center">
                          <div>
                            <span className="text-xs font-semibold text-gray-900 block">Enable Goods & Services Tax (GST)</span>
                            <span className="text-[10px] text-gray-400">Enable tax calculations at customer checkout</span>
                          </div>
                          <input
                            type="checkbox"
                            checked={taxEnabled}
                            onChange={e => setTaxEnabled(e.target.checked)}
                            className="w-9 h-5 rounded-full bg-gray-100 checked:bg-green-600 cursor-pointer appearance-none relative before:content-[''] before:absolute before:w-4 before:h-4 before:rounded-full before:bg-slate-100 before:top-0.5 before:left-0.5 before:transition-all checked:before:translate-x-4"
                          />
                        </div>
                        {taxEnabled && (
                          <div className="w-1/2 space-y-1 pl-1">
                            <label className="text-[9px] uppercase font-bold text-gray-400">Tax Rate Percentage (%)</label>
                            <input
                              type="number"
                              step="0.01"
                              value={taxRate}
                              onChange={e => setTaxRate(e.target.value)}
                              className="w-full p-2 bg-gray-50 text-gray-900 text-xs border border-gray-200 rounded-xl focus:outline-none"
                            />
                          </div>
                        )}
                      </div>

                      {/* Service Charge Settings */}
                      <div className="py-3.5 space-y-3">
                        <div className="flex justify-between items-center">
                          <div>
                            <span className="text-xs font-semibold text-gray-900 block">Enable Service Charges</span>
                            <span className="text-[10px] text-gray-400">Apply operational fees or service charges to checkout totals</span>
                          </div>
                          <input
                            type="checkbox"
                            checked={serviceChargeEnabled}
                            onChange={e => setServiceChargeEnabled(e.target.checked)}
                            className="w-9 h-5 rounded-full bg-gray-100 checked:bg-green-600 cursor-pointer appearance-none relative before:content-[''] before:absolute before:w-4 before:h-4 before:rounded-full before:bg-slate-100 before:top-0.5 before:left-0.5 before:transition-all checked:before:translate-x-4"
                          />
                        </div>
                        {serviceChargeEnabled && (
                          <div className="w-1/2 space-y-1 pl-1">
                            <label className="text-[9px] uppercase font-bold text-gray-400">Fee Percentage (%)</label>
                            <input
                              type="number"
                              step="0.01"
                              value={serviceChargeRate}
                              onChange={e => setServiceChargeRate(e.target.value)}
                              className="w-full p-2 bg-gray-50 text-gray-900 text-xs border border-gray-200 rounded-xl focus:outline-none"
                            />
                          </div>
                        )}
                      </div>
                    </div>

                    {hasOnlineOrdering && (
                    <div className="divide-y divide-slate-800/60 pt-2">
                      <div className="py-3.5 space-y-3">
                        <div className="flex justify-between items-center">
                          <div>
                            <span className="text-xs font-semibold text-gray-900 block">Razorpay Payment Gateway</span>
                            <span className="text-[10px] text-gray-400">Configure Razorpay credentials for customer payments</span>
                          </div>
                          <div className="flex items-center gap-2">
                            {settings?.paymentConfigured && !showPaymentFields && (
                              <span className="text-[9px] font-bold uppercase tracking-widest bg-emerald-500/10 text-emerald-400 border border-emerald-500/20 px-2 py-0.5 rounded-full">
                                Configured
                              </span>
                            )}
                            <button
                              type="button"
                              onClick={() => setShowPaymentFields(v => !v)}
                              className="text-[10px] text-green-600 hover:text-green-500 underline cursor-pointer"
                            >
                              {showPaymentFields ? 'Cancel' : settings?.paymentConfigured ? 'Update' : 'Configure'}
                            </button>
                          </div>
                        </div>

                        {showPaymentFields && (
                          <div className="space-y-3 p-3 bg-gray-50 rounded-xl border border-gray-100">
                            <div className="bg-green-50 border border-green-200 text-green-600 rounded-xl p-2.5 text-[10px]">
                              🔒 Credentials are encrypted at rest. Leave fields empty to keep existing values.
                              API secrets are never returned to the browser.
                            </div>

                            <div className="space-y-1">
                              <label className="text-[9px] uppercase font-bold text-gray-400 block">
                                Razorpay Key ID (rzp_test_... or rzp_live_...)
                              </label>
                              <input
                                type="text"
                                placeholder={settings?.paymentConfigured ? '••••••••• (leave empty to keep existing)' : 'rzp_test_xxxxxxxxxx'}
                                value={paymentApiKey}
                                onChange={e => setPaymentApiKey(e.target.value)}
                                className="w-full p-2 bg-gray-50 text-gray-900 text-xs border border-gray-200 rounded-xl focus:outline-none focus:border-green-600 font-mono"
                                autoComplete="off"
                              />
                            </div>

                            <div className="space-y-1">
                              <label className="text-[9px] uppercase font-bold text-gray-400 block">
                                Razorpay Key Secret (write-only)
                              </label>
                              <input
                                type="password"
                                placeholder={settings?.paymentConfigured ? '••••••••• (leave empty to keep existing)' : 'Enter Key Secret'}
                                value={paymentApiSecret}
                                onChange={e => setPaymentApiSecret(e.target.value)}
                                className="w-full p-2 bg-gray-50 text-gray-900 text-xs border border-gray-200 rounded-xl focus:outline-none focus:border-green-600 font-mono"
                                autoComplete="new-password"
                              />
                            </div>

                            <div className="space-y-1">
                              <label className="text-[9px] uppercase font-bold text-gray-400 block">
                                Webhook Secret (from Razorpay dashboard)
                              </label>
                              <input
                                type="password"
                                placeholder={settings?.paymentConfigured ? '••••••••• (leave empty to keep existing)' : 'Enter Webhook Secret'}
                                value={paymentWebhookSecret}
                                onChange={e => setPaymentWebhookSecret(e.target.value)}
                                className="w-full p-2 bg-gray-50 text-gray-900 text-xs border border-gray-200 rounded-xl focus:outline-none focus:border-green-600 font-mono"
                                autoComplete="new-password"
                              />
                            </div>

                            <p className="text-[9px] text-gray-400">
                              Find these in your Razorpay Dashboard → Settings → API Keys & Webhooks.
                            </p>
                          </div>
                        )}
                      </div>
                    </div>

                    )}
                    </>}
                    <button
                      type="submit"
                      disabled={saving}
                      className="w-full mt-2 py-3 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-700 hover:to-green-800 text-white font-bold rounded-xl text-sm flex items-center justify-center gap-2 transition-all cursor-pointer shadow-lg shadow-green-500/10"
                    >
                      <Save className="w-4 h-4" /> {saving ? 'Saving changes...' : 'Save Settings'}
                    </button>
                  </CardContent>
                </Card>
              </form>
            </div>

            {/* QR display column */}
            {!menuOnly && <div>
              <Card className="bg-gray-50 border-gray-200/85">
                <CardHeader>
                  <CardTitle className="text-base flex items-center gap-2">
                    <QrCode className="w-5 h-5 text-green-600" /> Restaurant Common QR
                  </CardTitle>
                  <CardDescription>Print and place this QR on customer tables/standees</CardDescription>
                </CardHeader>
                <CardContent className="flex flex-col items-center py-6 text-center">
                  {settings?.qrToken ? (
                    <div className="bg-slate-100 p-4 rounded-2xl shadow-xl border border-slate-200">
                      <QRCode value={menuLink} size={160} />
                    </div>
                  ) : (
                    <div className="w-40 h-40 rounded-2xl bg-white border border-gray-200 flex items-center justify-center text-gray-400 text-xs">
                      QR not available
                    </div>
                  )}
                  
                  {restaurantName && (
                    <div className="mt-3 text-gray-900 font-bold text-sm">
                      {restaurantName}
                    </div>
                  )}
                  
                  <p className="mt-2 text-xs text-gray-500 max-w-[240px]">
                    This QR opens the restaurant's public menu for customers to order.
                  </p>

                  <div className="mt-4 w-full text-left">
                    <span className="text-[10px] uppercase font-bold text-gray-400 block mb-1">Customer QR Link</span>
                    <div className="p-2.5 bg-gray-50 rounded-xl border border-gray-200 font-mono text-[10px] text-gray-500 break-all select-all select-none">
                      {menuLink || '—'}
                    </div>
                  </div>

                  <div className="flex gap-2.5 w-full mt-5">
                    <a
                      href={menuLink}
                      target="_blank"
                      rel="noreferrer"
                      className="flex-1 py-2 bg-white hover:bg-gray-100 border border-gray-200 text-gray-900 font-semibold rounded-xl text-xs flex items-center justify-center gap-1.5 transition-all"
                    >
                      <Info className="w-3.5 h-3.5" /> View Menu
                    </a>
                    <button
                      onClick={() => window.print()}
                      className="flex-1 py-2 bg-gradient-to-r from-green-600 to-green-700 hover:from-green-700 hover:to-green-800 text-white font-bold rounded-xl text-xs flex items-center justify-center gap-1.5 transition-all cursor-pointer"
                    >
                      <Printer className="w-3.5 h-3.5" /> Print Sign
                    </button>
                  </div>
                </CardContent>
              </Card>
            </div>}
          </div>
          
          {/* Print Sign View (Only visible during print) */}
          <div className="hidden print:flex flex-col items-center justify-center min-h-[90vh] bg-white text-black p-8 text-center space-y-8">
            <h1 className="text-5xl font-black mb-4">
               {restaurantName || (settings?.qrToken ? "Our Restaurant" : "Tablo")}
            </h1>
            <p className="text-2xl text-gray-700 font-medium">Scan to Order</p>
            {settings?.qrToken && (
              <div className="p-8 border-4 border-gray-900 rounded-3xl mt-8 mb-8 inline-block">
                <QRCode value={menuLink} size={400} />
              </div>
            )}
            <p className="text-xl text-gray-500 mt-8 font-mono">{menuLink}</p>
          </div>
          </>
        )}
      </div>
    </AppShell>
  );
};
