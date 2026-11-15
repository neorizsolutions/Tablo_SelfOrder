import { useEffect, useState, type FormEvent } from 'react';
import { apiClient } from '../../../services/api/client';

export function MenuThemeAccess({ restaurantId, initialEnabled }: { restaurantId: string; initialEnabled: boolean }) {
  const [enabled, setEnabled] = useState(initialEnabled);
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState('');

  async function toggle() {
    setSaving(true);
    setMessage('');
    try {
      const response = await apiClient<boolean>('/menutheme/restaurants/' + restaurantId + '/access', {
        method: 'PUT', body: JSON.stringify({ enabled: !enabled }),
      });
      if (!response.succeeded) throw new Error();
      setEnabled(!enabled);
      setMessage('Theme access saved.');
    } catch {
      setMessage('Could not save theme access.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="space-y-3 rounded-xl border bg-white p-5">
      <h2 className="font-semibold">Customer menu theme</h2>
      <p className="text-sm text-gray-600">Allow this restaurant to choose colors for its enabled Digital Menu and self-ordering menu. When off, both use Tablo green and white.</p>
      <button type="button" role="switch" aria-checked={enabled} disabled={saving} onClick={() => void toggle()}
        className={'inline-flex items-center gap-3 rounded-full px-4 py-2 text-sm font-semibold ' + (enabled ? 'bg-emerald-700 text-white' : 'bg-gray-100 text-gray-800')}>
        <span className="size-5 rounded-full border bg-white" aria-hidden="true" />
        {saving ? 'Saving…' : enabled ? 'Custom themes on' : 'Custom themes off'}
      </button>
      {message && <p role="status" className="text-sm">{message}</p>}
    </section>
  );
}

interface Theme { enabled: boolean; primaryColor: string; accentColor: string }

export function RestaurantMenuTheme() {
  const [theme, setTheme] = useState<Theme | null>(null);
  const [message, setMessage] = useState('');
  const [saving, setSaving] = useState(false);
  useEffect(() => {
    let active = true;
    void apiClient<Theme>('/menutheme').then(response => {
      if (!response.succeeded || !response.data) throw new Error();
      if (active) setTheme(response.data);
    }).catch(() => { if (active) setMessage('Could not load menu theme settings.'); });
    return () => { active = false; };
  }, []);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (!theme) return;
    setSaving(true);
    setMessage('');
    try {
      const response = await apiClient<boolean>('/menutheme', { method: 'PUT', body: JSON.stringify(theme) });
      setMessage(response.succeeded ? 'Menu colors saved.' : response.message ?? 'Could not save menu colors.');
    } catch {
      setMessage('Could not save menu colors.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="mb-5 rounded-xl border bg-white p-5">
      <h2 className="mb-2 font-semibold">Customer menu colors</h2>
      {theme?.enabled ? (
        <form className="flex flex-wrap items-end gap-4" onSubmit={event => void save(event)}>
          <label className="grid gap-1 text-sm">Primary color<input aria-label="Primary color" type="color" value={theme.primaryColor} onChange={event => setTheme({ ...theme, primaryColor: event.target.value })} /></label>
          <label className="grid gap-1 text-sm">Accent color<input aria-label="Accent color" type="color" value={theme.accentColor} onChange={event => setTheme({ ...theme, accentColor: event.target.value })} /></label>
          <button type="submit" disabled={saving} className="rounded-lg bg-emerald-700 px-3 py-2 text-sm text-white disabled:opacity-50">Save menu colors</button>
        </form>
      ) : <p className="text-sm text-gray-600">Your customer menus use Tablo green and white. Super Admin can enable custom colors for your restaurant.</p>}
      {message && <p role="status" className="mt-2 text-sm">{message}</p>}
    </section>
  );
}
