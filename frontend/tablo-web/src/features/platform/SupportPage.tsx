import { LifeBuoy, MessageCircle, Sparkles } from 'lucide-react';
import { AppShell } from '../../components/layout/AppShell';

export function SupportPage({ showEmergencyEmail = false }: { showEmergencyEmail?: boolean }) {
  return (
    <AppShell title="Support">
      <section className="relative mx-auto mt-8 max-w-2xl overflow-hidden rounded-3xl border border-emerald-100 bg-linear-to-b from-emerald-50 to-white px-6 py-14 text-center shadow-sm sm:py-20">
        <div aria-hidden="true" className="relative mx-auto mb-8 grid size-36 place-items-center">
          <span className="absolute inset-1 rounded-full border border-emerald-200" />
          <span className="absolute inset-4 rounded-full bg-emerald-100" />
          <span className="relative grid size-20 place-items-center rounded-3xl bg-emerald-700 text-white shadow-lg motion-safe:animate-[bounce_3s_ease-in-out_infinite]">
            <LifeBuoy className="size-10" strokeWidth={1.6} />
          </span>
          <span className="absolute -right-1 top-1 grid size-10 place-items-center rounded-xl border border-emerald-100 bg-white text-emerald-700 shadow-sm">
            <MessageCircle className="size-5" />
          </span>
          <Sparkles className="absolute bottom-3 left-1 size-6 text-emerald-700 motion-safe:animate-pulse" />
        </div>
        <p className="mb-3 text-sm font-semibold text-emerald-800">Support is coming soon</p>
        <h1 className="text-3xl font-bold tracking-tight text-gray-900 sm:text-4xl">Help is on the way</h1>
        <p className="mx-auto mt-4 max-w-sm text-base leading-relaxed text-gray-600">
          We’re building a place for you to ask questions and get help with Tablo.
        </p>
        {showEmergencyEmail && (
          <p className="mt-6 text-sm text-gray-700">
            For emergency support, email{' '}
            <a className="font-semibold text-emerald-800 underline" href="mailto:tablo@support.com">
              tablo@support.com
            </a>.
          </p>
        )}
      </section>
    </AppShell>
  );
}
