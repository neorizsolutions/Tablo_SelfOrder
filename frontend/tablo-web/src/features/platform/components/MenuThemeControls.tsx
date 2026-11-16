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
      <p className="text-sm text-gray-600">Allow this restaurant to choose a two-color theme for its Digital Menu and self-ordering menu. When off, both use Tablo green and white.</p>
      <button type="button" role="switch" aria-checked={enabled} disabled={saving} onClick={() => void toggle()}
        className={'inline-flex items-center gap-3 rounded-full px-4 py-2 text-sm font-semibold ' + (enabled ? 'bg-emerald-700 text-white' : 'bg-gray-100 text-gray-800')}>
        <span className="size-5 rounded-full border bg-white" aria-hidden="true" />
        {saving ? 'Saving…' : enabled ? 'Custom themes on' : 'Custom themes off'}
      </button>
      {message && <p role="status" className="text-sm">{message}</p>}
    </section>
  );
}

interface ThemePreset { name: string; primaryColor: string; accentColor: string }
interface Theme { enabled: boolean; primaryColor: string; accentColor: string; presets: ThemePreset[] }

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
      setMessage(response.succeeded ? 'Menu theme saved.' : response.message ?? 'Could not save menu theme.');
    } catch {
      setMessage('Could not save menu theme.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <section className="mb-5 rounded-xl border bg-white p-5">
      <h2 className="mb-2 font-semibold">Customer menu theme</h2>
      {theme?.enabled ? (
        <form className="space-y-4" onSubmit={event => void save(event)}>
          <fieldset disabled={saving}>
            <legend className="mb-3 text-sm text-gray-600">Choose from {theme.presets.length} color combinations. Your menu keeps its white background.</legend>
            <div className="grid max-h-96 gap-3 overflow-y-auto p-1 sm:grid-cols-2">
              {theme.presets.map(preset => {
                const selected = theme.primaryColor.toLowerCase() === preset.primaryColor &&
                  theme.accentColor.toLowerCase() === preset.accentColor;
                return (
                  <label key={preset.name} className={'flex cursor-pointer items-center gap-3 rounded-xl border p-3 ' +
                    (selected ? 'border-emerald-700 bg-emerald-50' : 'border-gray-200 bg-white')}>
                    <input type="radio" name="menuTheme" checked={selected}
                      onChange={() => setTheme({ ...theme, primaryColor: preset.primaryColor, accentColor: preset.accentColor })} />
                    <span aria-hidden="true" className="flex shrink-0 overflow-hidden rounded-lg border border-gray-200">
                      <span className="h-9 w-6" style={{ backgroundColor: preset.primaryColor }} />
                      <span className="h-9 w-6" style={{ backgroundColor: preset.accentColor }} />
                    </span>
                    <span className="text-sm font-medium text-gray-900">{preset.name}</span>
                  </label>
                );
              })}
            </div>
          </fieldset>
          <button type="submit" disabled={saving} className="rounded-lg bg-emerald-700 px-3 py-2 text-sm text-white disabled:opacity-50">{saving ? 'Saving…' : 'Save menu theme'}</button>
        </form>
      ) : <p className="text-sm text-gray-600">Your customer menus use Tablo green and white. Super Admin can enable custom colors for your restaurant.</p>}
      {message && <p role="status" className="mt-2 text-sm">{message}</p>}
    </section>
  );
}
