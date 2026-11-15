import { useState, type FormEvent } from 'react';
import { apiClient } from '../../../services/api/client';

export function AnnualFeeForm({ restaurantId, amount }: { restaurantId: string; amount?: number | null }) {
  const [value, setValue] = useState(amount?.toString() ?? '');
  const [saving, setSaving] = useState(false);
  const [message, setMessage] = useState('');

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setMessage('');
    setSaving(true);
    try {
      const result = await apiClient<boolean>('/platformbusiness/restaurants/' + restaurantId + '/annual-fee', {
        method: 'PUT',
        body: JSON.stringify({ amount: Number(value) }),
      });
      setMessage(result.succeeded ? 'Annual fee saved.' : result.message || 'Could not save the annual fee.');
    } catch {
      setMessage('Could not save the annual fee.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className="space-y-3 rounded-xl border bg-white p-5" onSubmit={event => void save(event)}>
      <h2 className="font-semibold">Annual subscription</h2>
      <p className="text-sm text-gray-600">This fee applies to future renewals until you update it.</p>
      <label className="flex flex-wrap items-center gap-2 text-sm">
        Annual fee (INR)
        <input className="rounded-lg border px-3 py-2" type="number" min="0.01" max="9999999999.99" step="0.01" required
          value={value} onChange={event => setValue(event.target.value)} />
      </label>
      <button className="rounded-lg bg-emerald-700 px-3 py-2 text-sm text-white disabled:opacity-50" type="submit" disabled={saving}>Save annual fee</button>
      {message && <p role="status" className="text-sm">{message}</p>}
    </form>
  );
}
