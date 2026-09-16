import React, { useState, useEffect, useRef } from 'react';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { adminApi } from '../../../services/api/adminApi';
import {
  Store,
  Save,
  RefreshCw,
  Building2,
  Phone,
  Image as ImageIcon,
  Upload,
  Trash2
} from 'lucide-react';

export const RestaurantProfilePage: React.FC = () => {
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [uploadingLogo, setUploadingLogo] = useState(false);
  const [error, setError] = useState<string | null>(null);

  // Form State
  const [name, setName] = useState('');
  const [phone, setPhone] = useState('');
  const [address, setAddress] = useState('');
  const [logo, setLogo] = useState('');

  const fileInputRef = useRef<HTMLInputElement>(null);

  const loadProfile = async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await adminApi.getProfile();
      if (res.succeeded && res.data) {
        setName(res.data.name);
        setPhone(res.data.phone || '');
        setAddress(res.data.address || '');
        setLogo(res.data.logo || '');
      } else {
        setError(res.message ?? 'Failed to load restaurant profile.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred while loading profile.');
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    loadProfile();
  }, []);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setSaving(true);
    setError(null);

    try {
      const res = await adminApi.updateProfile({
        name,
        phone,
        address
      });

      if (res.succeeded && res.data) {
        alert('Restaurant profile updated successfully!');
      } else {
        setError(res.message ?? 'Failed to update profile.');
      }
    } catch (err) {
      console.error(err);
      setError('Error saving profile changes.');
    } finally {
      setSaving(false);
    }
  };

  const handleUploadLogo = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    setUploadingLogo(true);
    setError(null);
    try {
      const res = await adminApi.uploadProfileLogo(file);
      if (res.succeeded && res.data) {
        setLogo(res.data.logo || '');
      } else {
        setError(res.message ?? 'Failed to upload logo.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred during logo upload.');
    } finally {
      setUploadingLogo(false);
      if (fileInputRef.current) fileInputRef.current.value = '';
    }
  };

  const handleRemoveLogo = async () => {
    if (!confirm('Are you sure you want to remove the restaurant logo?')) return;
    
    setUploadingLogo(true);
    setError(null);
    try {
      const res = await adminApi.removeProfileLogo();
      if (res.succeeded && res.data) {
        setLogo('');
      } else {
        setError(res.message ?? 'Failed to remove logo.');
      }
    } catch (err) {
      console.error(err);
      setError('An error occurred while removing logo.');
    } finally {
      setUploadingLogo(false);
    }
  };

  return (
    <AppShell title="Restaurant Profile">
      <div className="space-y-6">
        <div className="bg-slate-900/60 p-4 border border-slate-800 rounded-2xl flex flex-col md:flex-row items-center justify-between gap-4 select-none">
          <div>
            <h2 className="text-sm font-bold text-slate-200">Business Profile</h2>
            <p className="text-xs text-slate-400 mt-0.5">Manage your restaurant identity, contact details, and branding.</p>
          </div>
          <button
            onClick={loadProfile}
            disabled={loading || saving || uploadingLogo}
            className="p-2 bg-slate-950/60 hover:bg-slate-850 rounded-xl border border-slate-800 text-slate-400 hover:text-slate-200 cursor-pointer disabled:opacity-50"
          >
            <RefreshCw className={`w-4 h-4 ${loading ? 'animate-spin' : ''}`} />
          </button>
        </div>

        {error && (
          <div className="bg-rose-500/10 border border-rose-500/20 text-rose-400 p-4 rounded-xl text-sm">
            {error}
          </div>
        )}

        {loading ? (
          <div className="text-center py-12 text-slate-500 text-sm">
            <RefreshCw className="w-8 h-8 animate-spin mx-auto mb-3 text-amber-500" />
            Loading profile...
          </div>
        ) : (
          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            <div className="lg:col-span-2">
              <form onSubmit={handleSubmit}>
                <Card className="bg-slate-950/40 border-slate-800/85">
                  <CardHeader>
                    <CardTitle className="text-base flex items-center gap-2">
                      <Store className="w-5 h-5 text-amber-500" /> Identity & Contact
                    </CardTitle>
                    <CardDescription>
                      These details appear on your public menu and customer receipts.
                    </CardDescription>
                  </CardHeader>
                  <CardContent className="space-y-5">
                    <div className="space-y-1.5">
                      <label className="text-[10px] uppercase font-bold text-slate-500 flex items-center gap-1.5">
                        <Store className="w-3.5 h-3.5" /> Restaurant Name
                      </label>
                      <input
                        type="text"
                        required
                        value={name}
                        onChange={e => setName(e.target.value)}
                        className="w-full p-2.5 bg-slate-900 text-slate-200 text-sm border border-slate-800 rounded-xl focus:outline-none focus:border-amber-500 transition-colors"
                        placeholder="e.g. The Rustic Cafe"
                      />
                    </div>

                    <div className="space-y-1.5">
                      <label className="text-[10px] uppercase font-bold text-slate-500 flex items-center gap-1.5">
                        <Phone className="w-3.5 h-3.5" /> Contact Phone
                      </label>
                      <input
                        type="tel"
                        value={phone}
                        onChange={e => setPhone(e.target.value)}
                        className="w-full p-2.5 bg-slate-900 text-slate-200 text-sm border border-slate-800 rounded-xl focus:outline-none focus:border-amber-500 transition-colors"
                        placeholder="e.g. +91 98765 43210"
                      />
                    </div>

                    <div className="space-y-1.5">
                      <label className="text-[10px] uppercase font-bold text-slate-500 flex items-center gap-1.5">
                        <Building2 className="w-3.5 h-3.5" /> Physical Address
                      </label>
                      <textarea
                        rows={3}
                        value={address}
                        onChange={e => setAddress(e.target.value)}
                        className="w-full p-2.5 bg-slate-900 text-slate-200 text-sm border border-slate-800 rounded-xl focus:outline-none focus:border-amber-500 transition-colors resize-none"
                        placeholder="e.g. 123 Main Street, Bangalore..."
                      />
                    </div>

                    <button
                      type="submit"
                      disabled={saving}
                      className="w-full mt-4 py-3 bg-gradient-to-r from-amber-500 to-amber-600 hover:from-amber-600 hover:to-amber-700 text-slate-950 font-bold rounded-xl text-sm flex items-center justify-center gap-2 transition-all cursor-pointer shadow-lg shadow-amber-500/10 disabled:opacity-50"
                    >
                      <Save className="w-4 h-4" /> {saving ? 'Saving changes...' : 'Save Profile'}
                    </button>
                  </CardContent>
                </Card>
              </form>
            </div>

            {/* Logo Preview Column */}
            <div>
              <Card className="bg-slate-950/40 border-slate-800/85 h-full">
                <CardHeader>
                  <CardTitle className="text-base flex items-center gap-2">
                    <ImageIcon className="w-5 h-5 text-amber-500" /> Branding & Logo
                  </CardTitle>
                  <CardDescription>How your logo appears to customers</CardDescription>
                </CardHeader>
                <CardContent className="flex flex-col items-center justify-center py-6">
                  {uploadingLogo ? (
                    <div className="w-32 h-32 rounded-2xl bg-slate-900 border border-slate-800 flex flex-col items-center justify-center text-amber-500">
                      <RefreshCw className="w-6 h-6 animate-spin mb-2" />
                      <span className="text-xs text-slate-400">Uploading...</span>
                    </div>
                  ) : logo ? (
                    <div className="bg-white p-4 rounded-2xl shadow-xl border border-slate-200 max-w-full relative group">
                      <img 
                        src={logo} 
                        alt="Restaurant Logo" 
                        className="w-32 h-32 object-contain mx-auto"
                        onError={(e) => {
                          (e.target as HTMLImageElement).style.display = 'none';
                        }}
                      />
                    </div>
                  ) : (
                    <div className="w-32 h-32 rounded-2xl bg-slate-900 border border-slate-800 border-dashed flex flex-col items-center justify-center text-slate-500 p-4">
                      <ImageIcon className="w-8 h-8 mb-2 opacity-50" />
                      <span className="text-xs text-center">No logo provided</span>
                    </div>
                  )}

                  <div className="flex gap-3 mt-6 w-full">
                    <button
                      type="button"
                      disabled={uploadingLogo}
                      onClick={() => fileInputRef.current?.click()}
                      className="flex-1 py-2 bg-slate-800 hover:bg-slate-700 text-slate-200 text-xs font-semibold rounded-lg flex items-center justify-center gap-2 transition-colors disabled:opacity-50"
                    >
                      <Upload className="w-4 h-4" /> {logo ? 'Change' : 'Upload'}
                    </button>
                    {logo && (
                      <button
                        type="button"
                        disabled={uploadingLogo}
                        onClick={handleRemoveLogo}
                        className="py-2 px-3 bg-rose-500/10 hover:bg-rose-500/20 text-rose-400 text-xs font-semibold rounded-lg flex items-center justify-center gap-2 transition-colors disabled:opacity-50"
                      >
                        <Trash2 className="w-4 h-4" />
                      </button>
                    )}
                  </div>
                  <input
                    type="file"
                    ref={fileInputRef}
                    onChange={handleUploadLogo}
                    accept="image/jpeg,image/png,image/webp"
                    className="hidden"
                  />

                  <p className="text-xs text-slate-500 mt-5 text-center leading-relaxed">
                    Max size 5MB. JPG, PNG, WEBP.
                    <br />
                    Use a square transparent background for best results.
                  </p>
                </CardContent>
              </Card>
            </div>
          </div>
        )}
      </div>
    </AppShell>
  );
};
