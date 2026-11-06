import React, { useState, useEffect } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../auth/hooks/useAuth';
import { fetchPublicPlans, type PublicPlan } from '../../../services/api';
import {
  QrCode,
  ShoppingBag,
  Banknote,
  Scan,
  BarChart3,
  CheckCircle2,
  Check,
  ArrowRight,
  Smartphone,
  Layers,
  Menu,
  X,
  ChevronDown,
  Printer,
  ChevronUp,
} from 'lucide-react';

export const ProductOverviewPage: React.FC = () => {
  const { user, tenant, isAuthenticated, logout } = useAuth();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [plans, setPlans] = useState<PublicPlan[]>([]);
  const [loadingPlans, setLoadingPlans] = useState(true);
  const [billingCycle, setBillingCycle] = useState<'annual' | 'monthly'>('annual');
  const [openFaqIndex, setOpenFaqIndex] = useState<number | null>(0);

  useEffect(() => {
    let active = true;
    fetchPublicPlans()
      .then(res => {
        if (active && res.succeeded && res.data) {
          setPlans(res.data);
        }
      })
      .catch(() => { })
      .finally(() => {
        if (active) setLoadingPlans(false);
      });
    return () => {
      active = false;
    };
  }, []);

  // Smooth scroll
  const scrollToSection = (id: string) => {
    setMobileMenuOpen(false);
    const element = document.getElementById(id);
    if (element) {
      element.scrollIntoView({ behavior: 'smooth' });
    }
  };

  const dashboardPath = user?.role === 'PlatformAdmin' ? '/platform/dashboard' : '/dashboard';

  // Fallback / curated pricing amounts in case API plan amounts are loading or need monthly derived calculation
  const getPlanPricing = (plan: PublicPlan) => {
    let annual = plan.annualPrice;
    if (!annual || annual <= 0) {
      if (plan.slug === 'digital-menu') annual = 4999;
      else if (plan.slug === 'qr-ordering') annual = 14999;
      else if (plan.slug === 'complete') annual = 24999;
      else annual = 9999;
    }

    // Monthly price with ~20% premium over annual equivalent
    const monthlyEquivalent = Math.round(annual / 12);
    const monthly = plan.slug === 'digital-menu' ? 499 : plan.slug === 'qr-ordering' ? 1499 : 2499;

    return {
      annual,
      monthly,
      monthlyEquivalent
    };
  };

  const faqs = [
    {
      q: 'Do guests need to install an app or create an account to view the menu?',
      a: 'Never. Customers simply open their smartphone camera, tap the scanned QR notification, and instantly browse your restaurant menu in their mobile browser with lightning speed.'
    },
    {
      q: 'How does Counter Billing handle cash payments and change?',
      a: 'Staff select items with rapid search and category filters, tap "Collect Cash", and input the amount handed over. The screen automatically calculates the exact change due and generates an 80mm thermal receipt with a single click.'
    },
    {
      q: 'Can we start with the QR Digital Menu and upgrade to Online Ordering or Billing later?',
      a: 'Yes. Tablo is architected modularly. Your shared menu catalog, categories, and items remain intact when your plan changes—your platform administrator simply toggles the new capability.'
    },
    {
      q: 'Can staff access Counter Billing from a tablet at the front counter?',
      a: 'Yes. Tablo’s web interface is fully responsive and touch-optimized for tablets, iPads, touchscreen POS terminals, laptops, and desktop computers.'
    },
    {
      q: 'How do collection handovers prevent duplicate customer pickups?',
      a: 'When an order is paid online, the customer receives a unique QR collection token on their phone. Front staff scan the token using any camera device, which securely marks the order collected in real-time.'
    }
  ];

  return (
    <div className="min-h-screen bg-[#FAFBFA] text-slate-900 flex flex-col font-sans selection:bg-emerald-100 selection:text-emerald-900 antialiased">
      {/* ── HEADER ─────────────────────────────────────────────────────────── */}
      <header className="sticky top-0 z-50 bg-[#FAFBFA]/80 backdrop-blur-md border-b border-slate-200/60 transition-all">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between">
          {/* Brand */}
          <Link to="/" className="flex items-center gap-2.5 group">
            <div className="w-8 h-8 rounded-lg bg-emerald-600 flex items-center justify-center text-white shadow-xs group-hover:bg-emerald-700 transition duration-150">
              <QrCode className="w-4 h-4" />
            </div>
            <div className="flex items-center">
              <span className="font-extrabold text-xl tracking-tight text-slate-900">
                Tablo<span className="text-emerald-600">.</span>
              </span>
              {tenant && isAuthenticated && (
                <span className="hidden sm:inline-block ml-3 pl-3 border-l border-slate-200 text-xs font-semibold text-slate-500 truncate max-w-45">
                  {tenant.name}
                </span>
              )}
            </div>
          </Link>

          {/* Desktop Nav */}
          <nav className="hidden md:flex items-center gap-1 bg-white/70 px-3 py-1 rounded-full border border-slate-200/60 shadow-xs">
            <button
              onClick={() => window.scrollTo({ top: 0, behavior: 'smooth' })}
              className="px-3.5 py-1 text-xs font-semibold text-slate-600 hover:text-slate-900 hover:bg-slate-100/70 rounded-full transition cursor-pointer"
            >
              Overview
            </button>
            <button
              onClick={() => scrollToSection('capabilities')}
              className="px-3.5 py-1 text-xs font-semibold text-slate-600 hover:text-slate-900 hover:bg-slate-100/70 rounded-full transition cursor-pointer"
            >
              Capabilities
            </button>
            <button
              onClick={() => scrollToSection('plans')}
              className="px-3.5 py-1 text-xs font-semibold text-slate-600 hover:text-slate-900 hover:bg-slate-100/70 rounded-full transition cursor-pointer"
            >
              Plans & Pricing
            </button>
            <button
              onClick={() => scrollToSection('workflow')}
              className="px-3.5 py-1 text-xs font-semibold text-slate-600 hover:text-slate-900 hover:bg-slate-100/70 rounded-full transition cursor-pointer"
            >
              Workflow
            </button>
            <button
              onClick={() => scrollToSection('faq')}
              className="px-3.5 py-1 text-xs font-semibold text-slate-600 hover:text-slate-900 hover:bg-slate-100/70 rounded-full transition cursor-pointer"
            >
              FAQ
            </button>
          </nav>

          {/* Action */}
          <div className="hidden sm:flex items-center gap-3">
            {isAuthenticated ? (
              <div className="flex items-center gap-2">
                <button
                  onClick={() => navigate(dashboardPath)}
                  className="inline-flex items-center gap-2 px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-full shadow-xs transition cursor-pointer"
                >
                  Dashboard
                  <ArrowRight className="w-3.5 h-3.5" />
                </button>
                <button
                  onClick={() => logout()}
                  className="px-3 py-2 text-xs font-semibold text-slate-500 hover:text-slate-800 transition cursor-pointer"
                >
                  Sign Out
                </button>
              </div>
            ) : (
              <Link
                to="/login"
                className="inline-flex items-center gap-2 px-4.5 py-2 bg-slate-900 hover:bg-slate-800 text-white text-xs font-bold rounded-full shadow-xs transition"
              >
                Sign In
                <ArrowRight className="w-3.5 h-3.5" />
              </Link>
            )}
          </div>

          {/* Mobile hamburger */}
          <button
            onClick={() => setMobileMenuOpen(prev => !prev)}
            className="md:hidden p-2 text-slate-600 hover:text-slate-900 rounded-lg hover:bg-slate-100"
            aria-label="Toggle navigation menu"
          >
            {mobileMenuOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
          </button>
        </div>

        {/* Mobile Dropdown Menu */}
        {mobileMenuOpen && (
          <div className="md:hidden border-b border-slate-200 bg-white px-4 pt-2 pb-4 space-y-2 animate-in slide-in-from-top-2 duration-150">
            <button
              onClick={() => { setMobileMenuOpen(false); window.scrollTo({ top: 0, behavior: 'smooth' }); }}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-slate-50 rounded-lg"
            >
              Overview
            </button>
            <button
              onClick={() => scrollToSection('capabilities')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-slate-50 rounded-lg"
            >
              Capabilities
            </button>
            <button
              onClick={() => scrollToSection('plans')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-slate-50 rounded-lg"
            >
              Plans & Pricing
            </button>
            <button
              onClick={() => scrollToSection('workflow')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-slate-50 rounded-lg"
            >
              Workflow
            </button>
            <button
              onClick={() => scrollToSection('faq')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-slate-50 rounded-lg"
            >
              FAQ
            </button>
            <div className="pt-2 border-t border-slate-100 flex flex-col gap-2">
              {isAuthenticated ? (
                <>
                  <button
                    onClick={() => navigate(dashboardPath)}
                    className="w-full py-2.5 bg-emerald-600 text-white text-xs font-bold rounded-xl text-center shadow-xs"
                  >
                    Go to Dashboard
                  </button>
                  <button
                    onClick={() => logout()}
                    className="w-full py-2 text-xs font-semibold text-slate-500 text-center"
                  >
                    Sign Out
                  </button>
                </>
              ) : (
                <Link
                  to="/login"
                  className="w-full py-2.5 bg-slate-900 text-white text-xs font-bold rounded-xl text-center shadow-xs"
                >
                  Sign In
                </Link>
              )}
            </div>
          </div>
        )}
      </header>

      {/* ── HERO SECTION ───────────────────────────────────────────────────── */}
      <section className="relative overflow-hidden pt-12 pb-20 sm:pt-20 sm:pb-28 border-b border-slate-200/50">
        {/* Subtle minimalist radial ambient glow */}
        <div className="absolute top-1/4 left-1/2 -translate-x-1/2 -translate-y-1/2 w-175 h-100 bg-linear-to-tr from-emerald-100/40 via-teal-50/20 to-transparent blur-3xl -z-10 pointer-events-none" />

        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center max-w-3xl mx-auto space-y-6">
            {/* Top pill */}
            <div className="inline-flex items-center gap-2 px-3.5 py-1 rounded-full bg-white border border-slate-200/80 shadow-xs">
              <span className="w-1.5 h-1.5 rounded-full bg-emerald-500 animate-pulse" />
              <span className="text-[11px] font-bold text-slate-700 tracking-wider uppercase">
                Modern Restaurant Operations
              </span>
            </div>

            {/* Hero Title */}
            <h1 className="text-4xl sm:text-6xl font-black text-slate-900 tracking-tight leading-[1.08]">
              Scan. Order. Billed.{' '}
              <span className="block mt-1 text-transparent bg-clip-text bg-linear-to-r from-emerald-600 via-teal-600 to-emerald-700">
                Hospitality, Simplified.
              </span>
            </h1>

            {/* Subtitle */}
            <p className="text-base sm:text-lg text-slate-600 max-w-2xl mx-auto leading-relaxed font-normal">
              One unified platform for modern hospitality. Serve touchless QR menus at tables, accept seamless online mobile orders with Razorpay, and bill walk-in counter sales with instant cash change calculation.
            </p>

            {/* Hero CTAs */}
            <div className="pt-2 flex flex-wrap items-center justify-center gap-3">
              {isAuthenticated ? (
                <button
                  onClick={() => navigate(dashboardPath)}
                  className="inline-flex items-center gap-2 px-6 py-3 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-xs rounded-full shadow-xs transition active:scale-98 cursor-pointer"
                >
                  Open Dashboard
                  <ArrowRight className="w-3.5 h-3.5" />
                </button>
              ) : (
                <Link
                  to="/login"
                  className="inline-flex items-center gap-2 px-6 py-3 bg-slate-900 hover:bg-slate-800 text-white font-bold text-xs rounded-full shadow-xs transition active:scale-98"
                >
                  Sign In to Tablo
                  <ArrowRight className="w-3.5 h-3.5" />
                </Link>
              )}

              <button
                onClick={() => scrollToSection('plans')}
                className="inline-flex items-center gap-1.5 px-5 py-3 bg-white hover:bg-slate-50 border border-slate-200 text-slate-700 font-semibold text-xs rounded-full shadow-xs transition cursor-pointer"
              >
                View Plans & Pricing
                <ChevronDown className="w-3.5 h-3.5 text-slate-400" />
              </button>
            </div>

            {/* Proof Badges */}
            <div className="pt-8 flex flex-wrap items-center justify-center gap-x-8 gap-y-3 text-xs font-semibold text-slate-500">
              <div className="flex items-center gap-2">
                <Check className="w-4 h-4 text-emerald-600 stroke-[2.5]" />
                <span>Zero app download for diners</span>
              </div>
              <div className="flex items-center gap-2">
                <Check className="w-4 h-4 text-emerald-600 stroke-[2.5]" />
                <span>Razorpay & Cash collection</span>
              </div>
              <div className="flex items-center gap-2">
                <Check className="w-4 h-4 text-emerald-600 stroke-[2.5]" />
                <span>Real-time stock reservation</span>
              </div>
              <div className="flex items-center gap-2">
                <Check className="w-4 h-4 text-emerald-600 stroke-[2.5]" />
                <span>80mm thermal receipts</span>
              </div>
            </div>
          </div>

          {/* Interactive UI Showcase Showcase: Smartphone + Tablet Preview */}
          <div className="mt-14 max-w-5xl mx-auto">
            <div className="bg-white rounded-3xl border border-slate-200/80 shadow-xl shadow-slate-200/50 p-4 sm:p-7 relative overflow-hidden">
              <div className="grid md:grid-cols-12 gap-6 items-center">

                {/* Left Device: Diner Mobile Preview */}
                <div className="md:col-span-5 bg-slate-50 rounded-2xl p-4 border border-slate-200/70 space-y-3">
                  <div className="flex items-center justify-between pb-2 border-b border-slate-200">
                    <div className="flex items-center gap-2">
                      <Smartphone className="w-4 h-4 text-emerald-600" />
                      <span className="text-xs font-bold text-slate-900">Guest Mobile QR View</span>
                    </div>
                    <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded border border-emerald-200">
                      Table #04
                    </span>
                  </div>

                  <div className="space-y-2">
                    <div className="bg-white rounded-xl p-3 border border-slate-200 shadow-xs flex items-center justify-between">
                      <div>
                        <p className="text-xs font-bold text-slate-900">Truffle Mushroom Burger</p>
                        <p className="text-[10px] text-slate-500">Brioche bun, sautéed mushrooms</p>
                        <span className="text-xs font-black text-emerald-700 mt-1 inline-block">₹289.00</span>
                      </div>
                      <span className="px-3 py-1 bg-emerald-600 text-white text-[11px] font-bold rounded-lg shadow-xs">
                        Add +
                      </span>
                    </div>

                    <div className="bg-white rounded-xl p-3 border border-slate-200 shadow-xs flex items-center justify-between opacity-80">
                      <div>
                        <p className="text-xs font-bold text-slate-900">Cold Brew Iced Coffee</p>
                        <p className="text-[10px] text-slate-500">Slow-steeped Arabica, oat milk</p>
                        <span className="text-xs font-black text-emerald-700 mt-1 inline-block">₹160.00</span>
                      </div>
                      <span className="px-3 py-1 bg-slate-100 text-slate-700 text-[11px] font-bold rounded-lg">
                        Add +
                      </span>
                    </div>
                  </div>

                  <div className="p-2.5 bg-emerald-50 rounded-xl border border-emerald-100 text-[11px] font-medium text-emerald-800 flex items-center justify-between">
                    <span>Razorpay Instant Pay</span>
                    <span className="font-bold">UPI / Cards / NetBanking</span>
                  </div>
                </div>

                {/* Right Device: Staff Counter Billing POS View */}
                <div className="md:col-span-7 bg-slate-50 rounded-2xl p-4 border border-slate-200/70 space-y-3">
                  <div className="flex items-center justify-between pb-2 border-b border-slate-200">
                    <div className="flex items-center gap-2">
                      <Banknote className="w-4 h-4 text-emerald-600" />
                      <span className="text-xs font-bold text-slate-900">Staff Counter Billing Screen</span>
                    </div>
                    <span className="text-[10px] font-bold text-slate-600 bg-white px-2 py-0.5 rounded border border-slate-200">
                      Walk-in Order
                    </span>
                  </div>

                  <div className="bg-white rounded-xl p-3.5 border border-slate-200 shadow-xs space-y-2">
                    <div className="flex justify-between items-center text-xs font-bold text-slate-800 pb-2 border-b border-slate-100">
                      <span>Order #CB-1042 (2 items)</span>
                      <span className="text-sm font-black text-slate-900">Total: ₹449.00</span>
                    </div>

                    <div className="grid grid-cols-2 gap-2 text-[11px] text-slate-600">
                      <div className="p-2 bg-slate-50 rounded-lg border border-slate-100">
                        <span className="text-slate-400 block text-[10px]">Tendered Amount</span>
                        <span className="font-bold text-slate-900 text-xs">₹500.00 (Cash)</span>
                      </div>
                      <div className="p-2 bg-emerald-50 rounded-lg border border-emerald-100">
                        <span className="text-emerald-600 block text-[10px]">Change Due</span>
                        <span className="font-black text-emerald-800 text-xs">₹51.00</span>
                      </div>
                    </div>

                    <div className="pt-2 flex items-center justify-between">
                      <div className="flex items-center gap-2">
                        <Printer className="w-3.5 h-3.5 text-slate-500" />
                        <span className="text-[11px] font-semibold text-slate-600">Thermal Receipt Ready</span>
                      </div>
                      <span className="px-3 py-1 bg-emerald-600 text-white text-[11px] font-bold rounded-lg shadow-xs">
                        Print & Complete
                      </span>
                    </div>
                  </div>

                  <div className="p-2.5 bg-slate-100 rounded-xl border border-slate-200 text-[11px] font-medium text-slate-700 flex items-center justify-between">
                    <div className="flex items-center gap-2">
                      <Scan className="w-3.5 h-3.5 text-slate-600" />
                      <span>Collection Handover Scanner:</span>
                    </div>
                    <span className="font-bold text-slate-900">Zero duplicate handovers</span>
                  </div>
                </div>

              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ── CORE CAPABILITIES SECTION ───────────────────────────────────────── */}
      <section id="capabilities" className="py-20 sm:py-28 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 scroll-mt-16">
        <div className="max-w-3xl mx-auto text-center space-y-3 mb-16">
          <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-800 bg-emerald-50 px-3 py-1 rounded-full border border-emerald-200">
            Core Capabilities
          </span>
          <h2 className="text-3xl sm:text-4xl font-black text-slate-900 tracking-tight">
            Tailored operations for every restaurant format.
          </h2>
          <p className="text-base text-slate-600 max-w-xl mx-auto font-normal">
            Enable only what matches your service model. From casual cafés to high-volume dining and busy pickup counters.
          </p>
        </div>

        <div className="grid md:grid-cols-2 lg:grid-cols-3 gap-6">
          {/* Card 1 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <QrCode className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Touchless QR Digital Menu</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Guests scan your permanent table standee with any smartphone camera to browse your digital menu. Prices and availability update instantly without reprinting.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Permanent, reusable table QR standees</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Instant price & item visibility updates</span>
              </li>
            </ul>
          </div>

          {/* Card 2 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <ShoppingBag className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Mobile Ordering & Razorpay</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Empower diners to order and pay online directly from their phones via UPI, cards, and netbanking, reducing wait times and increasing table turnover.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Seamless Razorpay checkout integration</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Real-time stock concurrency reservation</span>
              </li>
            </ul>
          </div>

          {/* Card 3 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <Banknote className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Fast Counter POS Billing</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Dedicated cashier workstation screen designed for walk-in transactions. One-click cash tendered entry, exact change calculation, and receipt generation.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Instant cash change due calculation</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>80mm standard thermal receipt format</span>
              </li>
            </ul>
          </div>

          {/* Card 4 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <Scan className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Collection Handover Scanner</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Eliminate order confusion at busy pickup counters. Staff scan customer phone tokens with any camera device to verify and mark orders fulfilled.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Barcode token validation on pickup</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Protected against duplicate claims</span>
              </li>
            </ul>
          </div>

          {/* Card 5 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <BarChart3 className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Revenue & Order Analytics</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Breakdown sales by payment channel (Cash vs Online Razorpay) and order type (Counter vs QR). Export daily sales reports to Excel for bookkeeping.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Decoupled cash vs online revenue reporting</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>1-click spreadsheet export for accounting</span>
              </li>
            </ul>
          </div>

          {/* Card 6 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-7 shadow-xs hover:border-slate-300 hover:shadow-md transition-all flex flex-col justify-between">
            <div className="space-y-4">
              <div className="w-10 h-10 rounded-xl bg-emerald-50 text-emerald-700 flex items-center justify-center font-bold">
                <Layers className="w-5 h-5" />
              </div>
              <h3 className="text-lg font-bold text-slate-900">Unified Catalog & Modifiers</h3>
              <p className="text-xs text-slate-600 leading-relaxed">
                Maintain one central catalog for dine-in QR ordering, public browsing, and counter billing. Organize categories, customize modifiers, and manage low-stock limits.
              </p>
            </div>
            <ul className="pt-5 mt-4 border-t border-slate-100 space-y-2 text-xs text-slate-600">
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Single menu source across all channels</span>
              </li>
              <li className="flex items-center gap-2">
                <Check className="w-3.5 h-3.5 text-emerald-600 shrink-0" />
                <span>Custom modifier groups & add-on pricing</span>
              </li>
            </ul>
          </div>
        </div>
      </section>

      {/* ── PLANS & SUITABLE PRICING SECTION ─────────────────────────────────── */}
      <section id="plans" className="py-20 sm:py-28 bg-white border-y border-slate-200/70 scroll-mt-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="max-w-3xl mx-auto text-center space-y-4 mb-14">
            <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-800 bg-emerald-50 px-3 py-1 rounded-full border border-emerald-200">
              Plans & Pricing
            </span>
            <h2 className="text-3xl sm:text-5xl font-black text-slate-900 tracking-tight">
              Straightforward pricing for modern dining.
            </h2>
            <p className="text-base text-slate-600 max-w-xl mx-auto font-normal">
              Select the plan that matches your restaurant’s scale. Transparent pricing with zero hidden commission per order.
            </p>

            {/* Interactive Cadence Toggle */}
            <div className="pt-4 flex items-center justify-center gap-3">
              <div className="bg-slate-100 p-1 rounded-full border border-slate-200/80 inline-flex items-center">
                <button
                  type="button"
                  onClick={() => setBillingCycle('annual')}
                  className={`px-4 py-1.5 rounded-full text-xs font-bold transition-all cursor-pointer ${billingCycle === 'annual'
                      ? 'bg-white text-slate-900 shadow-xs'
                      : 'text-slate-500 hover:text-slate-800'
                    }`}
                >
                  Billed Annually
                  <span className="ml-1.5 text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded-full border border-emerald-200">
                    Save 20%
                  </span>
                </button>
                <button
                  type="button"
                  onClick={() => setBillingCycle('monthly')}
                  className={`px-4 py-1.5 rounded-full text-xs font-bold transition-all cursor-pointer ${billingCycle === 'monthly'
                      ? 'bg-white text-slate-900 shadow-xs'
                      : 'text-slate-500 hover:text-slate-800'
                    }`}
                >
                  Billed Monthly
                </button>
              </div>
            </div>
          </div>

          {/* Cards Grid */}
          {loadingPlans && plans.length === 0 ? (
            <div className="flex justify-center items-center min-h-75">
              <div className="animate-spin rounded-full h-8 w-8 border-b-2 border-emerald-600"></div>
            </div>
          ) : (
            <div className="grid md:grid-cols-3 gap-8 max-w-6xl mx-auto items-stretch">
              {plans.map(p => {
                const pricing = getPlanPricing(p);
                const displayPrice = billingCycle === 'annual' ? pricing.annual : pricing.monthly;
                const cadenceLabel = billingCycle === 'annual' ? '/ year' : '/ month';

                return (
                  <div
                    key={p.id}
                    className={`bg-white rounded-3xl p-8 flex flex-col justify-between transition-all duration-200 relative ${p.isRecommended
                        ? 'border-2 border-emerald-500 shadow-xl shadow-emerald-500/10 scale-102 z-10'
                        : 'border border-slate-200/90 shadow-xs hover:border-slate-300 hover:shadow-md'
                      }`}
                  >
                    {p.isRecommended && (
                      <div className="absolute -top-3.5 left-1/2 -translate-x-1/2 px-3.5 py-0.5 bg-emerald-600 text-white font-black text-[10px] uppercase tracking-wider rounded-full shadow-xs">
                        Most Popular
                      </div>
                    )}

                    <div className="space-y-6">
                      <div>
                        <h3 className="text-xl font-black text-slate-900">{p.name}</h3>
                        <p className="text-xs text-slate-500 mt-2 min-h-8.5 leading-relaxed">
                          {p.description || 'Comprehensive restaurant operations package.'}
                        </p>
                      </div>

                      {/* Price Display */}
                      <div className="pt-4 border-t border-slate-100">
                        <div className="flex items-baseline gap-1.5">
                          <span className="text-4xl sm:text-5xl font-black text-slate-900 tracking-tight">
                            ₹{displayPrice.toLocaleString('en-IN')}
                          </span>
                          <span className="text-xs font-semibold text-slate-500">{cadenceLabel}</span>
                        </div>
                        {billingCycle === 'annual' && (
                          <p className="text-[11px] text-emerald-700 font-medium mt-1">
                            Equivalent to ₹{pricing.monthlyEquivalent.toLocaleString('en-IN')}/mo
                          </p>
                        )}
                        {billingCycle === 'monthly' && (
                          <p className="text-[11px] text-slate-400 font-medium mt-1">
                            Billed month-to-month, cancel anytime
                          </p>
                        )}
                      </div>

                      {/* Included Capabilities List */}
                      <div className="space-y-3 pt-3 border-t border-slate-100">
                        <div className="text-[11px] font-bold text-slate-700 uppercase tracking-wider">
                          What's included:
                        </div>
                        <ul className="space-y-2.5 text-xs text-slate-600">
                          {p.includedModules.includes('DigitalMenu') && (
                            <li className="flex items-start gap-2.5">
                              <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
                              <span className="font-medium text-slate-800">Touchless QR Digital Menu</span>
                            </li>
                          )}
                          {p.includedModules.includes('OnlineOrdering') && (
                            <li className="flex items-start gap-2.5">
                              <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
                              <span className="font-medium text-slate-800">Mobile Ordering & Razorpay Payments</span>
                            </li>
                          )}
                          {p.includedModules.includes('CollectionScanner') && (
                            <li className="flex items-start gap-2.5">
                              <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
                              <span className="font-medium text-slate-800">Collection Handover Verification</span>
                            </li>
                          )}
                          {p.includedModules.includes('CounterBilling') && (
                            <li className="flex items-start gap-2.5">
                              <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
                              <span className="font-medium text-slate-800">Counter Cash POS & 80mm Receipts</span>
                            </li>
                          )}
                          {p.includedModules.includes('Reports') && (
                            <li className="flex items-start gap-2.5">
                              <CheckCircle2 className="w-4 h-4 text-emerald-600 shrink-0 mt-0.5" />
                              <span className="font-medium text-slate-800">Revenue Analytics & Excel Export</span>
                            </li>
                          )}
                          <li className="flex items-start gap-2.5">
                            <Check className="w-4 h-4 text-slate-400 shrink-0 mt-0.5" />
                            <span>Centralized Menu Catalog Management</span>
                          </li>
                          <li className="flex items-start gap-2.5">
                            <Check className="w-4 h-4 text-slate-400 shrink-0 mt-0.5" />
                            <span>Staff Account Roles & Tenant Isolation</span>
                          </li>
                        </ul>
                      </div>
                    </div>

                    {/* Action Button */}
                    <div className="pt-8 mt-6 border-t border-slate-100">
                      {isAuthenticated ? (
                        <button
                          onClick={() => navigate(dashboardPath)}
                          className={`w-full py-3 rounded-xl font-bold text-xs flex items-center justify-center gap-2 transition cursor-pointer ${p.isRecommended
                              ? 'bg-emerald-600 hover:bg-emerald-700 text-white shadow-xs'
                              : 'bg-slate-900 hover:bg-slate-800 text-white'
                            }`}
                        >
                          Go to Dashboard
                          <ArrowRight className="w-4 h-4" />
                        </button>
                      ) : (
                        <Link
                          to="/login"
                          className={`w-full py-3 rounded-xl font-bold text-xs flex items-center justify-center gap-2 transition ${p.isRecommended
                              ? 'bg-emerald-600 hover:bg-emerald-700 text-white shadow-xs'
                              : 'bg-slate-900 hover:bg-slate-800 text-white'
                            }`}
                        >
                          Choose Plan
                          <ArrowRight className="w-3.5 h-3.5" />
                        </Link>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          )}

          {/* Pricing Note */}
          <div className="mt-12 text-center text-xs text-slate-500 max-w-xl mx-auto leading-relaxed">
            All plans include SSL encryption, automatic data backups, and unlimited guest visits. Upgrades or custom enterprise additions can be configured instantly.
          </div>
        </div>
      </section>

      {/* ── WORKFLOW SECTION ───────────────────────────────────────────────── */}
      <section id="workflow" className="py-20 sm:py-28 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 scroll-mt-16">
        <div className="max-w-3xl mb-14">
          <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-800 bg-emerald-50 px-3 py-1 rounded-full border border-emerald-200">
            Operational Workflow
          </span>
          <h2 className="text-3xl sm:text-4xl font-black text-slate-900 tracking-tight mt-3">
            Three simple steps to streamlined dining.
          </h2>
          <p className="text-base text-slate-600 mt-2 font-normal">
            Designed for frictionless adoption by existing restaurant staff and diners.
          </p>
        </div>

        <div className="grid md:grid-cols-3 gap-8">
          {/* Step 1 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-8 shadow-xs relative">
            <span className="text-4xl font-black text-slate-200 select-none block mb-4">
              01
            </span>
            <h3 className="text-lg font-bold text-slate-900 mb-2">
              Configure Menu & Tables
            </h3>
            <p className="text-xs text-slate-600 leading-relaxed font-normal">
              Upload items, descriptions, and add-on modifiers in the management dashboard. Print permanent QR standees directly from the interface.
            </p>
          </div>

          {/* Step 2 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-8 shadow-xs relative">
            <span className="text-4xl font-black text-slate-200 select-none block mb-4">
              02
            </span>
            <h3 className="text-lg font-bold text-slate-900 mb-2">
              Guests Scan or Cashiers Bill
            </h3>
            <p className="text-xs text-slate-600 leading-relaxed font-normal">
              Dine-in guests scan table standees to browse or pay online, while walk-in customers are billed immediately at the counter with instant change calculation.
            </p>
          </div>

          {/* Step 3 */}
          <div className="bg-white rounded-2xl border border-slate-200/90 p-8 shadow-xs relative">
            <span className="text-4xl font-black text-slate-200 select-none block mb-4">
              03
            </span>
            <h3 className="text-lg font-bold text-slate-900 mb-2">
              Fulfill & Hand Over
            </h3>
            <p className="text-xs text-slate-600 leading-relaxed font-normal">
              Kitchen prepares the orders, and pickup staff verify customer collection tokens with the integrated camera barcode scanner to ensure zero mistaken handovers.
            </p>
          </div>
        </div>
      </section>

      {/* ── FAQ SECTION ────────────────────────────────────────────────────── */}
      <section id="faq" className="py-20 bg-slate-100/60 border-t border-slate-200/70 scroll-mt-16">
        <div className="max-w-4xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center space-y-3 mb-12">
            <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-800 bg-emerald-50 px-3 py-1 rounded-full border border-emerald-200">
              Frequently Asked Questions
            </span>
            <h2 className="text-3xl font-black text-slate-900 tracking-tight">
              Got questions? We've got answers.
            </h2>
          </div>

          <div className="space-y-3">
            {faqs.map((faq, idx) => {
              const isOpen = openFaqIndex === idx;
              return (
                <div
                  key={idx}
                  className="bg-white rounded-2xl border border-slate-200/80 shadow-xs overflow-hidden transition"
                >
                  <button
                    type="button"
                    onClick={() => setOpenFaqIndex(isOpen ? null : idx)}
                    className="w-full p-5 text-left flex justify-between items-center gap-4 cursor-pointer hover:bg-slate-50/50 transition"
                  >
                    <span className="text-sm font-bold text-slate-900">{faq.q}</span>
                    <span className="text-slate-400 shrink-0">
                      {isOpen ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
                    </span>
                  </button>
                  {isOpen && (
                    <div className="px-5 pb-5 pt-1 text-xs text-slate-600 leading-relaxed border-t border-slate-100">
                      {faq.a}
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      </section>

      {/* ── FINAL CALL TO ACTION ───────────────────────────────────────────── */}
      <section className="py-20 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="bg-slate-900 rounded-3xl p-8 sm:p-14 text-center text-white shadow-xl relative overflow-hidden">
          <div className="max-w-2xl mx-auto space-y-5 relative z-10">
            <h2 className="text-3xl sm:text-4xl font-black tracking-tight">
              Elevate your restaurant operations today.
            </h2>
            <p className="text-slate-400 text-xs sm:text-sm leading-relaxed">
              Join modern restaurants using Tablo to eliminate order errors, increase turnover, and streamline front-of-house operations.
            </p>
            <div className="pt-3 flex justify-center">
              {isAuthenticated ? (
                <button
                  onClick={() => navigate(dashboardPath)}
                  className="inline-flex items-center gap-2 px-7 py-3.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-xs rounded-full shadow-md transition cursor-pointer"
                >
                  Go to Dashboard
                  <ArrowRight className="w-4 h-4" />
                </button>
              ) : (
                <Link
                  to="/login"
                  className="inline-flex items-center gap-2 px-7 py-3.5 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-xs rounded-full shadow-md transition"
                >
                  Sign In to Tablo
                  <ArrowRight className="w-4 h-4" />
                </Link>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* ── FOOTER ─────────────────────────────────────────────────────────── */}
      <footer className="mt-auto border-t border-slate-200/80 bg-white py-8 text-xs text-slate-500">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col sm:flex-row items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <span className="font-extrabold text-sm text-slate-900">
              Tablo<span className="text-emerald-600">.</span>
            </span>
            <span>— Restaurant Management & Dining Platform</span>
          </div>

          <div className="flex items-center gap-6 text-slate-600 font-medium">
            <Link to="/login" className="hover:text-slate-900 transition">
              Staff Sign In
            </Link>
            <button
              onClick={() => scrollToSection('plans')}
              className="hover:text-slate-900 transition cursor-pointer"
            >
              Plans
            </button>
            <button
              onClick={() => window.scrollTo({ top: 0, behavior: 'smooth' })}
              className="hover:text-slate-900 transition cursor-pointer"
            >
              Back to Top
            </button>
          </div>

          <div className="text-slate-400">
            © {new Date().getFullYear()} Tablo. All rights reserved.
          </div>
        </div>
      </footer>
    </div>
  );
};
