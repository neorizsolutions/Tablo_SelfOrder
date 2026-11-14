import { useEffect, useState, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { AppShell } from '../../../components/layout/AppShell';
import { useRestaurantOperations } from '../restaurantOperations';
import { getBusinessRecords, getSignups, inr, saveBusinessRecord, utcToday, type BusinessKind, type BusinessRecord, type Signup } from '../businessApi';

const titles = { payment: 'Tablo Billing', case: 'Support Cases', 'follow-up': 'Follow-ups', reports: 'Business Reports' };
const field = 'rounded-md border border-gray-300 px-3 py-2';
const button = 'rounded-md bg-emerald-700 px-4 py-2 text-white disabled:opacity-50';

export function PlatformBusinessPage({ kind }: { kind: BusinessKind | 'reports' }) {
  const { entries, error: restaurantsError } = useRestaurantOperations();
  const [records, setRecords] = useState<BusinessRecord[] | null>(null);
  const [signups, setSignups] = useState<Signup[]>([]);
  const [params, setParams] = useSearchParams();
  const [restaurantId, setRestaurantId] = useState(() => params.get('restaurant') ?? '');
  const [editing, setEditing] = useState<BusinessRecord | null>(null);
  const [month, setMonth] = useState(utcToday().slice(0, 7));
  const [showClosed, setShowClosed] = useState(false);
  const [feedback, setFeedback] = useState('');
  const [loadError, setLoadError] = useState(false);
  const [saving, setSaving] = useState(false);
  const [billFilter, setBillFilter] = useState('all');
  const annualFee = entries?.find(entry => entry.restaurant.id === restaurantId)?.restaurant.annualSubscriptionAmount;
  const payment = kind === 'payment';

  useEffect(() => {
    let active = true;
    void Promise.all([getBusinessRecords(), kind === 'reports' ? getSignups() : null]).then(([result, signupResult]) => {
      if (!result.succeeded || !result.data || (signupResult && (!signupResult.succeeded || !signupResult.data))) throw new Error();
      if (!active) return;
      setRecords(result.data);
      setSignups(signupResult?.data ?? []);
    }).catch(() => { if (active) setLoadError(true); });
    return () => { active = false; };
  }, [kind]);

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const form = event.currentTarget;
    const data = new FormData(form);
    const value = (name: string) => String(data.get(name) ?? '').trim() || null;
    const details = { date: value('date'), assignee: value('assignee'), priority: value('priority'), notes: value('notes') };
    setSaving(true);
    setFeedback('');
    try {
      const result = await saveBusinessRecord(editing ? { ...details, closed: data.has('closed') } : {
        ...details, kind, restaurantId, title: payment ? value('method') : value('title'),
        reference: value('reference'), amount: payment ? annualFee ?? Number(value('amount')) : null,
        renewalDate: value('renewalDate'), linkedCaseId: value('linkedCaseId'), exceptionLogId: value('exceptionLogId'),
      }, editing?.id);
      if (!result.succeeded) throw new Error();
      setEditing(null);
      setRestaurantId('');
      form.reset();
      const updated = await getBusinessRecords();
      if (!updated.succeeded || !updated.data) {
        setFeedback('Saved. Refresh the page to see the updated list.');
        return;
      }
      setRecords(updated.data);
      setFeedback('Saved.');
    } catch {
      setFeedback('Could not complete the request. Check the record list before retrying.');
    } finally {
      setSaving(false);
    }
  }

  const payments = records?.filter(record => record.kind === 'payment' && record.date.startsWith(month)) ?? [];
  const monthlySignups = signups.filter(signup => signup.createdUtc.startsWith(month));
  const latestPayments = new Map<string, BusinessRecord>();
  for (const record of records ?? []) {
    if (record.kind === 'payment' && !latestPayments.has(record.restaurantId)) latestPayments.set(record.restaurantId, record);
  }
  const billingRows = entries?.map(({ restaurant, days, dueDate }) => {
    const last = latestPayments.get(restaurant.id);
    const status = days < 0 ? 'Overdue' : last?.renewalDate === dueDate ? 'Paid' : last ? 'Payment needs review' : 'No payment recorded';
    return { restaurant, status, last };
  });

  function printBill(record: BusinessRecord) {
    const preview = window.open('', '_blank', 'popup');
    if (!preview) {
      setFeedback('Allow pop-ups for Tablo to print the bill.');
      return;
    }
    preview.opener = null;
    preview.document.title = 'Tablo subscription bill';
    const doc = preview.document;
    const style = doc.createElement('style');
    style.textContent = '@page{size:A4;margin:18mm}*{box-sizing:border-box}body{font:15px system-ui;color:#16251f;margin:40px auto;padding:0 24px;max-width:760px}header{display:flex;justify-content:space-between;align-items:center;border-bottom:2px solid #047857;padding-bottom:20px}img{width:135px;height:auto}h1{font-size:24px;margin:0}small{color:#465b51}dl{display:grid;grid-template-columns:1fr 1fr;gap:20px;margin:28px 0}dt{font-size:12px;color:#465b51}dd{margin:4px 0 0;overflow-wrap:anywhere}table{border-collapse:collapse;width:100%}th,td{padding:12px;text-align:left;border-bottom:1px solid #cbd5cf}th:last-child,td:last-child{text-align:right}tfoot{font-weight:bold}@media print{body{margin:0;padding:0}}';
    doc.head.append(style);

    const header = doc.createElement('header');
    const logo = doc.createElement('img');
    logo.alt = 'Tablo';
    logo.src = new URL('/logo.png', window.location.origin).href;
    const title = doc.createElement('h1');
    title.textContent = 'Subscription receipt';
    header.append(logo, title);

    const details = doc.createElement('dl');
    const fields = [
      ['Billed to', record.restaurantName],
      ['Receipt number', 'TAB-' + record.id.toUpperCase()],
      ['Paid on (UTC)', record.date],
      ['Payment method', record.title],
      ['Payment reference', record.reference ?? '—'],
      ['Next renewal (UTC)', record.renewalDate ?? '—'],
    ];
    for (const [label, value] of fields) {
      const group = doc.createElement('div');
      const term = doc.createElement('dt');
      const description = doc.createElement('dd');
      term.textContent = label;
      description.textContent = value;
      group.append(term, description);
      details.append(group);
    }

    const table = doc.createElement('table');
    const columns = table.createTHead().insertRow();
    for (const label of ['Description', 'Amount (INR)']) {
      const column = doc.createElement('th');
      column.scope = 'col';
      column.textContent = label;
      columns.append(column);
    }
    const amount = inr.format(record.amount ?? 0);
    const item = table.createTBody().insertRow();
    item.insertCell().textContent = 'Tablo annual subscription';
    item.insertCell().textContent = amount;
    const total = table.createTFoot().insertRow();
    total.insertCell().textContent = 'Total paid';
    total.insertCell().textContent = amount;
    doc.body.append(header, details, table);
    void logo.decode().catch(() => {}).then(() => {
      if (!preview.closed) {
        preview.focus();
        preview.print();
      }
    });
  }
  const dueToday = kind === 'follow-up' && params.get('due') === 'today';
  const selectedCase = kind === 'case' ? params.get('case') : null;
  const visible = records?.filter(record => record.kind === kind
    && (payment || (selectedCase ? record.id === selectedCase : record.closed === showClosed))
    && (!dueToday || record.date === utcToday()));

  function exportCsv() {
    const cell = (value: string | number) => {
      const text = String(value);
      return '"' + (/^[\s]*[=+@-]/.test(text) ? "'" + text : text).replaceAll('"', '""') + '"';
    };
    const rows = [
      ['Type', 'Restaurant', 'Date (UTC)', 'Amount (INR)', 'Reference', 'Next renewal date'],
      ...payments.map(record => ['Payment', record.restaurantName, record.date, record.amount ?? '', record.reference ?? '', record.renewalDate ?? '']),
      ...monthlySignups.map(signup => ['Signup', signup.name, signup.createdUtc.slice(0, 10), '', '', '']),
    ];
    const url = URL.createObjectURL(new Blob([rows.map(row => row.map(cell).join(',')).join('\r\n')], { type: 'text/csv;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'tablo-business-' + month + '.csv';
    link.click();
    setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  return (
    <AppShell>
      <div className="mx-auto max-w-6xl space-y-5">
        <h1 className="text-3xl font-bold">{titles[kind]}</h1>
        {feedback && <p role="status">{feedback}</p>}
        {loadError && <p role="alert">Could not load business records.</p>}
        {!records && !loadError && <p role="status">Loading business records…</p>}
        {kind === 'reports' ? (
          <section className="space-y-4 rounded-xl border bg-white p-5">
            <label className="flex flex-wrap items-center gap-3">Reporting month (UTC)
              <input className={field} type="month" value={month} onChange={event => { if (event.target.value) setMonth(event.target.value); }} />
            </label>
            {records && (
              <>
                <dl className="grid gap-4 sm:grid-cols-4">
                  <div><dt>Configured annual fees</dt><dd className="text-2xl font-bold">{entries ? inr.format(entries.reduce((total, entry) => total + (entry.restaurant.annualSubscriptionAmount ?? 0), 0)) : '—'}</dd></div>
                  <div><dt>Subscription collections</dt><dd className="text-2xl font-bold">{inr.format(payments.reduce((total, item) => total + (item.amount ?? 0), 0))}</dd></div>
                  <div><dt>Renewal payments recorded</dt><dd className="text-2xl font-bold">{payments.length}</dd></div>
                  <div><dt>Restaurant signups</dt><dd className="text-2xl font-bold">{monthlySignups.length}</dd></div>
                </dl>
                <button className={button} type="button" onClick={exportCsv}>Export CSV</button>
              </>
            )}
          </section>
        ) : (
          <>
            {restaurantsError && <p role="alert">Could not load the restaurant directory.</p>}
            {payment && records && billingRows && (
              <section className="space-y-4 rounded-xl border bg-white p-5">
                <h2 className="text-lg font-semibold">Billing summary</h2>
                <dl className="grid grid-cols-2 gap-4 sm:grid-cols-4">
                  <div><dt>Paid</dt><dd className="text-xl font-bold">{billingRows.filter(row => row.status === 'Paid').length}</dd></div>
                  <div><dt>Overdue</dt><dd className="text-xl font-bold">{billingRows.filter(row => row.status === 'Overdue').length}</dd></div>
                  <div><dt>No payment recorded</dt><dd className="text-xl font-bold">{billingRows.filter(row => row.status === 'No payment recorded').length}</dd></div>
                  <div><dt>Collected this month</dt><dd className="text-xl font-bold">{inr.format(payments.reduce((sum, entry) => sum + (entry.amount ?? 0), 0))}</dd></div>
                </dl>
                <label className="flex items-center gap-2 text-sm">Billing status
                  <select className={field} value={billFilter} onChange={event => setBillFilter(event.target.value)}>
                    <option value="all">All restaurants</option><option>Paid</option><option>Overdue</option><option>No payment recorded</option><option>Payment needs review</option>
                  </select>
                </label>
                {billingRows.filter(row => billFilter === 'all' || row.status === billFilter).map(({ restaurant, status, last }) => (
                  <div className="flex flex-wrap items-center justify-between gap-2 border-t pt-3 text-sm" key={restaurant.id}>
                    <div><Link className="font-semibold underline" to={'/platform/restaurants/' + restaurant.id}>{restaurant.name}</Link>
                      <span className="ml-2">{status}</span>{last && <p className="text-gray-600">Last paid {inr.format(last.amount ?? 0)} on {last.date}</p>}
                    </div>
                    {last && <button className="rounded-md border px-3 py-1.5" type="button" onClick={() => printBill(last)}>Print latest bill</button>}
                  </div>
                ))}
              </section>
            )}
            <form key={editing?.id ?? 'create'} onSubmit={event => void save(event)} className="grid gap-3 rounded-xl border bg-white p-5 sm:grid-cols-2">
              <h2 className="font-semibold sm:col-span-2">{editing ? 'Update ' + editing.title : payment ? 'Record verified subscription payment' : kind === 'case' ? 'Open a support case' : 'Schedule a follow-up'}</h2>
              {!editing && <label className="grid gap-1">Restaurant
                <select className={field} required value={restaurantId} onChange={event => setRestaurantId(event.target.value)}>
                  <option value="">Select a restaurant</option>
                  {entries?.map(({ restaurant }) => <option key={restaurant.id} value={restaurant.id}>{restaurant.name}</option>)}
                </select>
              </label>}
              {!payment && !editing && <label className="grid gap-1">Title<input className={field} name="title" required maxLength={160} /></label>}
              <label className="grid gap-1">{payment ? 'Payment date (UTC)' : 'Follow-up date (UTC)'}
                <input className={field} name="date" type="date" required defaultValue={editing?.date ?? utcToday()} max={payment ? utcToday() : undefined} />
              </label>
              {payment ? (
                <>
                  <label className="grid gap-1">Payment method
                    <select className={field} name="method">
                      <option>Bank transfer</option>
                      <option>UPI</option>
                      <option>Card</option>
                      <option>Cash</option>
                    </select>
                  </label>
                  <label className="grid gap-1">Amount (INR)<input className={field} key={restaurantId} name="amount" type="number" defaultValue={annualFee ?? undefined} readOnly={annualFee != null} min="0.01" max="9999999999.99" step="0.01" required /></label>
                  <label className="grid gap-1">Payment reference<input className={field} name="reference" required maxLength={120} /></label>
                  <label className="grid gap-1">Next renewal date (UTC)<input className={field} name="renewalDate" type="date" required /></label>
                </>
              ) : (
                <>
                  <label className="grid gap-1">Assigned admin<input className={field} name="assignee" maxLength={160} defaultValue={editing?.assignee ?? ''} /></label>
                  <label className="grid gap-1">Priority<select className={field} name="priority" defaultValue={editing?.priority ?? 'Normal'}><option>Low</option><option>Normal</option><option>High</option></select></label>
                  {!editing && kind === 'case' && <label className="grid gap-1">Exception Log ID<input className={field} name="exceptionLogId" pattern="[0-9a-fA-F-]{36}" /></label>}
                  {!editing && kind === 'follow-up' && <label className="grid gap-1">Support case
                    <select className={field} name="linkedCaseId" key={restaurantId}>
                      <option value="">None</option>
                      {records?.filter(record => record.kind === 'case' && record.restaurantId === restaurantId).map(record => <option key={record.id} value={record.id}>{record.title}</option>)}
                    </select>
                  </label>}
                  {editing && <label className="flex items-center gap-2"><input type="checkbox" name="closed" defaultChecked={editing.closed} /> Mark closed</label>}
                </>
              )}
              <label className="grid gap-1 sm:col-span-2">Internal notes<textarea className={field} name="notes" maxLength={4000} defaultValue={editing?.notes ?? ''} /></label>
              <div className="flex gap-3">
                <button className={button} disabled={saving || (!editing && !restaurantId)} type="submit">{saving ? 'Saving…' : 'Save'}</button>
                {editing && <button type="button" onClick={() => setEditing(null)}>Cancel</button>}
              </div>
            </form>
            {!payment && <label className="flex items-center gap-2"><input type="checkbox" checked={showClosed} onChange={event => setShowClosed(event.target.checked)} /> Show closed records</label>}
            {(dueToday || selectedCase) && <button type="button" className="text-emerald-800 underline" onClick={() => setParams({})}>Clear filter</button>}
            {visible?.length === 0 && <p>No records to show.</p>}
            {visible?.map(record => (
              <article key={record.id} className="space-y-2 rounded-xl border bg-white p-4">
                <h2 className="font-semibold">{record.title}{record.amount !== null && ' · ' + inr.format(record.amount)}</h2>
                <p className="text-sm"><Link className="underline" to={'/platform/restaurants/' + record.restaurantId}>{record.restaurantName}</Link> · {record.date}{record.priority && ' · ' + record.priority}{record.assignee && ' · ' + record.assignee}</p>
                {record.reference && <p className="text-sm">Reference {record.reference} · Next renewal {record.renewalDate}</p>}
                {record.exceptionLogId && <p className="text-sm"><Link className="underline" to="/platform/exception-logs">Exception log</Link> {record.exceptionLogId}</p>}
                {record.linkedCaseId && <p className="text-sm"><Link className="underline" to={'/platform/support?case=' + record.linkedCaseId}>{records?.find(item => item.id === record.linkedCaseId)?.title ?? 'Support case'}</Link></p>}
                {record.notes && <p className="whitespace-pre-wrap break-words text-sm text-gray-700">{record.notes}</p>}
                {payment && <button className="rounded-md border px-3 py-1.5 text-sm" type="button" onClick={() => printBill(record)}>Print bill</button>}
                {!payment && <button className="text-sm font-medium text-emerald-800 underline" type="button" onClick={() => { setEditing(record); window.scrollTo(0, 0); }}>Edit</button>}
              </article>
            ))}
          </>
        )}
      </div>
    </AppShell>
  );
}
