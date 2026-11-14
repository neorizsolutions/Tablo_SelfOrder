import { useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import { updateRestaurantRenewalDate } from '../../../services/api';
import { useRestaurantOperations } from '../restaurantOperations';
import { inr } from '../businessApi';

export function PlatformOperationsPage({ mode }: { mode: 'attention' | 'renewals' }) {
  const { entries, error, refresh } = useRestaurantOperations();
  const [params, setParams] = useSearchParams();
  const [feedback, setFeedback] = useState('');
  const [saving, setSaving] = useState(false);
  const renewals = mode === 'renewals';
  const filter = params.get('status') ?? 'all';
  const visible = entries?.filter(({ days, reasons }) => renewals
    ? (filter === 'overdue' ? days < 0 : filter === 'upcoming' ? days >= 0 && days <= 30 : true)
    : filter === 'onboarding' || reasons.length > 0);

  async function saveDate(event: FormEvent<HTMLFormElement>, id: string) {
    event.preventDefault();
    const renewalDate = String(new FormData(event.currentTarget).get('renewalDate'));
    setSaving(true);
    setFeedback('');
    try {
      const result = await updateRestaurantRenewalDate(id, renewalDate);
      if (!result.succeeded) throw new Error();
      setFeedback('Renewal date saved.');
      refresh();
    } catch {
      setFeedback('Could not save the renewal date. Choose a future date and retry.');
    } finally {
      setSaving(false);
    }
  }

  return (
    <AppShell>
      <div className="mx-auto max-w-5xl space-y-5">
        <h1 className="text-3xl font-bold">{renewals ? 'Restaurant Renewals' : 'Needs Attention'}</h1>
        <p className="text-sm text-gray-600">
          {renewals ? 'Review annual renewal dates (UTC), draft reminders, and update the next due date after payment.' : 'Review access and setup issues that may prevent a restaurant from operating.'}
        </p>
        {renewals && (
          <label className="flex items-center gap-2 text-sm">
            Renewal status
            <select className="rounded-lg border p-2" value={filter} onChange={event => setParams({ status: event.target.value })}>
              <option value="all">All renewals</option>
              <option value="upcoming">Due within 30 days</option>
              <option value="overdue">Overdue</option>
            </select>
          </label>
        )}
        {!renewals && (
          <nav className="flex gap-4 text-sm" aria-label="Restaurant setup views">
            <button type="button" aria-pressed={filter !== 'onboarding'} onClick={() => setParams({})}>Setup issues</button>
            <button type="button" aria-pressed={filter === 'onboarding'} onClick={() => setParams({ status: 'onboarding' })}>Onboarding</button>
          </nav>
        )}
        {feedback && <p role="status">{feedback}</p>}
        {error && <p role="alert">Could not load restaurant records. <button type="button" className="underline" onClick={refresh}>Retry</button></p>}
        {!entries && !error && <p role="status">Loading restaurants…</p>}
        {visible?.length === 0 && <p>{renewals ? 'No renewals match this filter.' : 'All restaurants passed the setup checks.'}</p>}
        {visible?.map(({ restaurant, dueDate, days, reasons }) => (
          <article key={restaurant.id} className="space-y-3 rounded-xl border border-gray-200 bg-white p-4">
            <Link className="font-semibold text-emerald-800 hover:underline" to={'/platform/restaurants/' + restaurant.id}>{restaurant.name}</Link>
            {renewals ? (
              <>
                <p className="text-sm text-gray-700">
                  <time dateTime={dueDate}>{dueDate}</time> · {days < 0 ? `${-days} days overdue` : days === 0 ? 'Due today' : `Due in ${days} days`}
                </p>
                <p className="text-sm text-gray-700">Annual fee {restaurant.annualSubscriptionAmount == null ? 'unset' : inr.format(restaurant.annualSubscriptionAmount)}</p>
                <div className="flex flex-wrap items-end gap-3 text-sm">
                  <form className="flex flex-wrap items-end gap-2" onSubmit={event => void saveDate(event, restaurant.id)}>
                    <label className="grid gap-1">
                      Next renewal date
                      <input className="rounded-lg border p-2" type="date" name="renewalDate" required />
                    </label>
                    <button className="rounded-lg bg-emerald-700 px-3 py-2 text-white disabled:opacity-50" type="submit" disabled={saving}>Save date</button>
                  </form>
                  {restaurant.ownerEmail && (
                    <a className="rounded-lg border px-3 py-2" href={`mailto:${encodeURIComponent(restaurant.ownerEmail)}?subject=${encodeURIComponent('Tablo annual renewal')}&body=${encodeURIComponent(`Hello,\n\nThe Tablo annual subscription for ${restaurant.name} is due on ${dueDate} (UTC). Please contact us to arrange renewal.\n\nThank you.`)}`}>Draft reminder</a>
                  )}
                  <Link className="rounded-lg border px-3 py-2" to={'/platform/billing?restaurant=' + restaurant.id}>Record renewal payment</Link>
                  <Link className="rounded-lg border px-3 py-2" to={'/platform/restaurants/' + restaurant.id}>Manage access</Link>
                </div>
              </>
            ) : <p className="text-sm text-gray-700">{reasons.length ? reasons.join(' · ') : 'Ready based on setup checks'}</p>}
          </article>
        ))}
      </div>
    </AppShell>
  );
}
