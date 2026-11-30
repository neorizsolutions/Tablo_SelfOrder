import { useEffect, useRef, useState } from 'react';
import { LifeBuoy, MessageCircle, RefreshCw, Send } from 'lucide-react';
import { AppShell } from '../../components/layout/AppShell';
import { useAuth } from '../auth/hooks/useAuth';
import { supportApi, type SupportConversation, type SupportMessage } from '../../services/api/supportApi';

export function SupportPage() {
  const { user } = useAuth();
  const team = user?.role === 'PlatformAdmin' || user?.role === 'SupportAgent';
  const [conversations, setConversations] = useState<SupportConversation[]>([]);
  const [selected, setSelected] = useState<SupportConversation | null>(null);
  const [search, setSearch] = useState('');
  const [inboxPage, setInboxPage] = useState(1);
  const [inboxPages, setInboxPages] = useState(0);
  const [inboxLoading, setInboxLoading] = useState(team);
  const [inboxError, setInboxError] = useState<string | null>(null);
  const [messages, setMessages] = useState<SupportMessage[]>([]);
  const [messagePage, setMessagePage] = useState(1);
  const [messagePages, setMessagePages] = useState(0);
  const [messagesLoading, setMessagesLoading] = useState(false);
  const [messageError, setMessageError] = useState<string | null>(null);
  const [sendError, setSendError] = useState<string | null>(null);
  const [draft, setDraft] = useState('');
  const [sending, setSending] = useState(false);
  const [refresh, setRefresh] = useState(0);
  const retry = useRef<{ restaurantId: string; body: string; id: string } | null>(null);
  const messageEnd = useRef<HTMLDivElement>(null);
  const restaurantId = team ? selected?.restaurantId : user?.restaurantId;
  const restaurantName = team ? selected?.restaurantName : user?.restaurantName;
  const latestMessageId = messages.at(-1)?.id;

  useEffect(() => {
    if (!team) return;
    let cancelled = false;
    const load = async (silent = false) => {
      if (!silent) setInboxLoading(true);
      try {
        const res = await supportApi.conversations(inboxPage, search);
        if (cancelled) return;
        if (!res.succeeded || !res.data) throw new Error(res.message || 'Unable to load conversations.');
        setConversations(res.data.items); setInboxPages(res.data.totalPages); setInboxError(null);
      } catch (error) { if (!cancelled) setInboxError(error instanceof Error ? error.message : 'Unable to load conversations.'); }
      finally { if (!cancelled) setInboxLoading(false); }
    };
    const debounce = setTimeout(() => void load(), 200);
    const interval = setInterval(() => void load(true), 10000);
    return () => { cancelled = true; clearTimeout(debounce); clearInterval(interval); };
  }, [team, inboxPage, search, refresh]);

  useEffect(() => {
    if (!restaurantId) return;
    let cancelled = false;
    const load = async (silent = false) => {
      if (!silent) setMessagesLoading(true);
      try {
        const res = await supportApi.messages(restaurantId, messagePage);
        if (cancelled) return;
        if (!res.succeeded || !res.data) throw new Error(res.message || 'Unable to load messages.');
        setMessages(res.data.items); setMessagePages(res.data.totalPages); setMessageError(null);
      } catch (error) { if (!cancelled) setMessageError(error instanceof Error ? error.message : 'Unable to load messages.'); }
      finally { if (!cancelled) setMessagesLoading(false); }
    };
    void load();
    const interval = messagePage === 1 ? setInterval(() => void load(true), 10000) : undefined;
    return () => { cancelled = true; clearInterval(interval); };
  }, [restaurantId, messagePage, refresh]);

  useEffect(() => { if (messagePage === 1) messageEnd.current?.scrollIntoView({ block: 'nearest' }); }, [latestMessageId, messagePage]);

  const selectConversation = (conversation: SupportConversation) => {
    if (sending) return;
    setSelected(conversation); setMessages([]); setMessageError(null); setSendError(null); setMessagePage(1); setDraft(''); retry.current = null;
  };
  const send = async (event: React.FormEvent) => {
    event.preventDefault();
    const body = draft.trim();
    if (!restaurantId || !body || sending) return;
    const pending = retry.current?.restaurantId === restaurantId && retry.current.body === body ? retry.current : { restaurantId, body, id: crypto.randomUUID() };
    retry.current = pending; setSending(true); setSendError(null);
    try {
      const res = await supportApi.send(restaurantId, body, pending.id);
      if (!res.succeeded || !res.data) throw new Error(res.message || 'Message was not confirmed. Retry to check delivery.');
      setDraft(''); retry.current = null; setMessagePage(1); setRefresh(value => value + 1);
    } catch (error) { setSendError(error instanceof Error ? error.message : 'Unable to send. Your message is kept here; please retry.'); }
    finally { setSending(false); }
  };

  return <AppShell title={team ? 'Support Inbox' : 'Support'}>
    <div className="mb-5 flex flex-wrap items-center justify-between gap-3">
      <div><h1 className="flex items-center gap-2 text-xl font-bold text-gray-900"><LifeBuoy className="size-6 text-emerald-700" />{team ? 'Restaurant Support' : 'How can we help?'}</h1>
        <p className="mt-1 text-sm text-gray-500">{team ? 'Private conversations with restaurants.' : 'Message the Tablo support team. Your conversation is private to your restaurant and our team.'}</p></div>
      <button type="button" onClick={() => setRefresh(value => value + 1)} className="flex items-center gap-2 rounded-xl border border-gray-200 bg-white px-3 py-2 text-sm font-semibold"><RefreshCw className="size-4" />Refresh</button>
    </div>
    <div className={`grid gap-4 ${team ? 'lg:grid-cols-[300px_minmax(0,1fr)]' : ''}`}>
      {team && <aside className="min-w-0 rounded-2xl border border-gray-200 bg-white p-3">
        <label className="text-xs font-semibold text-gray-600">Find a restaurant<input type="search" value={search} onChange={event => { setSearch(event.target.value); setInboxPage(1); }} placeholder="Search restaurants..." className="mt-1 mb-3 w-full rounded-xl border border-gray-200 p-2 text-sm" /></label>
        {inboxError && <p role="alert" className="mb-2 text-sm text-rose-700">{inboxError}</p>}
        <div className="max-h-64 overflow-y-auto lg:max-h-[60vh]">
          {inboxLoading ? <p className="p-3 text-sm text-gray-500">Loading conversations...</p> : conversations.length === 0 ? <p className="p-3 text-sm text-gray-500">No restaurants found.</p> : conversations.map(conversation =>
            <button key={conversation.restaurantId} type="button" disabled={sending} onClick={() => selectConversation(conversation)} aria-pressed={selected?.restaurantId === conversation.restaurantId} className={`mb-1 w-full rounded-xl p-3 text-left disabled:opacity-50 ${selected?.restaurantId === conversation.restaurantId ? 'bg-emerald-50 ring-1 ring-emerald-200' : 'hover:bg-gray-50'}`}>
              <span className="block truncate text-sm font-bold text-gray-900">{conversation.restaurantName}</span><span className="mt-1 block truncate text-xs text-gray-500">{conversation.lastMessage || 'Start a conversation'}</span>
              {conversation.updatedUtc && <time className="mt-1 block text-[10px] text-gray-400">{new Date(conversation.updatedUtc).toLocaleString()}</time>}
            </button>)}
        </div>
        {inboxPages > 1 && <div className="mt-3 flex items-center justify-between text-xs"><button disabled={inboxPage <= 1 || inboxLoading} onClick={() => setInboxPage(value => value - 1)}>Previous</button><span>{inboxPage} / {inboxPages}</span><button disabled={inboxPage >= inboxPages || inboxLoading} onClick={() => setInboxPage(value => value + 1)}>Next</button></div>}
      </aside>}
      <section aria-label="Support conversation" className="flex min-w-0 flex-col overflow-hidden rounded-2xl border border-gray-200 bg-white">
        {!restaurantId ? <div className="grid min-h-96 place-content-center p-8 text-center text-gray-500"><MessageCircle className="mx-auto mb-3 size-10 text-emerald-700" /><p>Select a restaurant to read or send messages.</p></div> : <>
          <header className="border-b border-gray-100 px-5 py-4"><h2 className="font-bold text-gray-900">{team ? restaurantName : 'Tablo Support'}</h2><p className="mt-1 text-xs text-gray-500">{team ? 'Support and Super Admin can reply here.' : restaurantName} · New messages refresh every 10 seconds.</p></header>
          <div className="flex items-center justify-between border-b border-gray-100 px-4 py-2 text-xs"><button disabled={messagesLoading || messagePage >= messagePages} onClick={() => setMessagePage(value => value + 1)} className="font-semibold text-emerald-800 disabled:text-gray-300">Older messages</button><button disabled={messagesLoading || messagePage === 1} onClick={() => setMessagePage(1)} className="font-semibold text-emerald-800 disabled:text-gray-300">Latest messages</button></div>
          {messageError && <p role="alert" className="m-4 rounded-xl bg-rose-50 p-3 text-sm text-rose-700">{messageError} Use Refresh to retry.</p>}
          <div role="log" aria-label="Messages" aria-busy={messagesLoading} className="h-[50vh] min-h-64 space-y-4 overflow-y-auto bg-gray-50/50 p-4 sm:p-5">
            {messagesLoading ? <p className="text-center text-sm text-gray-500">Loading messages...</p> : !messageError && messages.length === 0 ? <p className="py-12 text-center text-sm text-gray-500">No messages yet. Send a message to start the conversation.</p> : messages.map(message =>
              <article key={message.id} className={`max-w-[90%] rounded-2xl px-4 py-3 sm:max-w-[80%] ${message.fromSupport === team ? 'ml-auto bg-emerald-700 text-white' : 'border border-gray-200 bg-white text-gray-900'}`}>
                <p className="mb-1 text-xs font-bold">{message.senderName}{message.fromSupport ? ' · Support' : ' · Restaurant'}</p><p className="whitespace-pre-wrap break-words text-sm leading-relaxed [overflow-wrap:anywhere]">{message.body}</p><time dateTime={message.createdUtc} className="mt-2 block text-[10px] opacity-70">{new Date(message.createdUtc).toLocaleString()}</time>
              </article>)}<div ref={messageEnd} />
          </div>
          <form onSubmit={send} className="border-t border-gray-100 p-4">
            {sendError && <p role="alert" className="mb-2 text-sm text-rose-700">{sendError}</p>}
            <label htmlFor="support-message" className="mb-2 block text-xs font-semibold text-gray-600">Your message</label>
            <textarea id="support-message" value={draft} onChange={event => setDraft(event.target.value)} maxLength={4000} rows={3} disabled={sending} placeholder="Describe what you need help with..." className="w-full resize-y rounded-xl border border-gray-200 p-3 text-sm outline-none focus:border-emerald-600 disabled:opacity-50" />
            <div className="mt-2 flex items-center justify-between gap-3"><span className="text-xs text-gray-400">{draft.length} / 4000</span><button type="submit" disabled={sending || !draft.trim()} className="flex items-center gap-2 rounded-xl bg-emerald-700 px-5 py-2.5 text-sm font-bold text-white hover:bg-emerald-800 disabled:opacity-50"><Send className="size-4" />{sending ? 'Sending...' : 'Send Message'}</button></div>
          </form>
        </>}
      </section>
    </div>
  </AppShell>;
}
