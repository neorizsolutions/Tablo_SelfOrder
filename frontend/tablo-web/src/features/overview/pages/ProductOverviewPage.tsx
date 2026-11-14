import React, { useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '../../auth/hooks/useAuth';
import {
  Scan,
  BarChart3,
  Check,
  ArrowRight,
  Menu,
  X,
  ChevronDown,
  ChevronUp,
  Printer,
  Receipt,
  Search,
  Store,
  Plus,
  Minus,
  Mail,
  FileSpreadsheet,
  ToggleRight,
  CheckCircle2,
} from 'lucide-react';

export const ProductOverviewPage: React.FC = () => {
  const { user, tenant, isAuthenticated, logout } = useAuth();
  const navigate = useNavigate();
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);
  const [openFaqIndex, setOpenFaqIndex] = useState<number | null>(0);

  // Interactive demo states for visual showcases
  const [demoStockQty, setDemoStockQty] = useState<number>(4);
  const [demoItemAvailable, setDemoItemAvailable] = useState<boolean>(true);
  const [demoCashTendered, setDemoCashTendered] = useState<number>(600);

  const scrollToSection = (id: string) => {
    setMobileMenuOpen(false);
    const element = document.getElementById(id);
    if (element) {
      element.scrollIntoView({ behavior: 'smooth' });
    }
  };

  const dashboardPath = user?.role === 'PlatformAdmin' ? '/platform/dashboard' : '/dashboard';

  // Calculations for interactive Counter Billing ticket preview
  const demoTotal = 556.5;
  const demoChangeDue = Math.max(0, demoCashTendered - demoTotal);

  const faqs = [
    {
      q: 'Do guests need to install an app or register to browse or order?',
      a: 'Never. Diners simply point their smartphone camera at the table QR standee. The menu opens immediately in their mobile browser with zero app installation, zero registration, and zero passwords.',
    },
    {
      q: 'How does Counter Billing handle walk-in cash payments and change?',
      a: 'Cashiers tap or search menu items, click "Collect Cash", and input the cash amount handed over. Tablo calculates the exact change due on screen and formats an 80mm thermal receipt for printing with one click.',
    },
    {
      q: 'Can staff find and reprint past customer receipts if counter sales are closed?',
      a: 'Yes. Even when counter sales are disabled for the day, staff with order.view permissions can access Receipt Lookup from the dashboard or counter screen, enter the bill number, and reprint the receipt.',
    },
    {
      q: 'When does inventory update in the verified workflows?',
      a: 'Stock is reserved immediately upon checkout and deducted when an online payment is verified. For walk-in counter sales, stock deducts the moment staff complete the cash transaction, preventing overselling.',
    },
    {
      q: 'What kind of revenue and sales reporting does Tablo include?',
      a: 'Tablo provides daily sales visibility separated by payment gateway (Cash vs Razorpay Online) and order channel (Dine-in QR vs Counter Walk-in), with 1-click Excel export for your bookkeeper. It does not replace full general-ledger accounting.',
    },
    {
      q: 'What hardware and printers are required to run Tablo?',
      a: 'Any device with a modern web browser—including iPads, Android tablets, touch POS terminals, and laptops. Receipts print to standard 80mm thermal receipt printers (Star, Epson, ESC-POS) using your browser’s print driver.',
    },
  ];


  return (
    <div className="min-h-screen bg-[#FAFAF8] text-slate-900 flex flex-col font-sans selection:bg-emerald-100 selection:text-emerald-900 antialiased">
      {/* ── HEADER ─────────────────────────────────────────────────────────── */}
      <a href="#main-content" className="sr-only focus:not-sr-only focus:fixed focus:left-4 focus:top-4 focus:z-[60] focus:rounded-lg focus:bg-white focus:p-3">Skip to content</a>
      <header className="sticky top-0 z-50 bg-[#FAFAF8]/95 backdrop-blur-xs border-b border-emerald-100">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 h-16 flex items-center justify-between">
          {/* Brand Logo */}
          <Link to="/" className="flex items-center gap-2">
            <img src="/logo.png" alt="Tablo" className="h-8 w-auto object-contain" />
            {tenant && isAuthenticated && (
              <span className="hidden sm:inline-block ml-2 pl-3 border-l border-emerald-200 text-xs font-semibold text-emerald-800 truncate max-w-48">
                {tenant.name}
              </span>
            )}
          </Link>

          {/* Navigation Links */}
          <nav className="hidden md:flex items-center gap-7 text-sm font-semibold text-slate-600">
            <button
              onClick={() => scrollToSection('guest-flow')}
              className="hover:text-emerald-600 transition cursor-pointer"
            >
              Guest Ordering
            </button>
            <button
              onClick={() => scrollToSection('counter-flow')}
              className="hover:text-emerald-600 transition cursor-pointer"
            >
              Counter Billing
            </button>
            <button
              onClick={() => scrollToSection('inventory-flow')}
              className="hover:text-emerald-600 transition cursor-pointer"
            >
              Menu & Stock
            </button>
            
            <button
              onClick={() => scrollToSection('faq')}
              className="hover:text-emerald-600 transition cursor-pointer"
            >
              FAQ
            </button>
          </nav>

          {/* Header Action */}
          <div className="hidden sm:flex items-center gap-3">
            {isAuthenticated ? (
              <div className="flex items-center gap-2">
                <button
                  onClick={() => navigate(dashboardPath)}
                  className="inline-flex items-center gap-2 px-4.5 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-lg shadow-xs transition cursor-pointer"
                >
                  <span>Dashboard</span>
                  <ArrowRight className="w-3.5 h-3.5" />
                </button>
                <button
                  onClick={() => logout()}
                  className="px-3 py-2 text-xs font-semibold text-slate-500 hover:text-emerald-700 transition cursor-pointer"
                >
                  Sign Out
                </button>
              </div>
            ) : (
              <Link
                to="/login"
                className="inline-flex items-center gap-2 px-5 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-lg shadow-xs transition"
              >
                <span>Sign In</span>
                <ArrowRight className="w-3.5 h-3.5" />
              </Link>
            )}
          </div>

          {/* Mobile Hamburger */}
          <button
            onClick={() => setMobileMenuOpen((prev) => !prev)}
            className="md:hidden p-2 text-slate-600 hover:text-emerald-700 rounded-lg hover:bg-emerald-50 transition"
            aria-label="Toggle navigation menu"
          >
            {mobileMenuOpen ? <X className="w-5 h-5" /> : <Menu className="w-5 h-5" />}
          </button>
        </div>

        {/* Mobile Dropdown */}
        {mobileMenuOpen && (
          <div className="md:hidden border-b border-emerald-100 bg-white px-4 pt-2 pb-4 space-y-1">
            <button
              onClick={() => scrollToSection('guest-flow')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-emerald-50 hover:text-emerald-800 rounded-md transition"
            >
              Guest Ordering
            </button>
            <button
              onClick={() => scrollToSection('counter-flow')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-emerald-50 hover:text-emerald-800 rounded-md transition"
            >
              Counter Billing
            </button>
            <button
              onClick={() => scrollToSection('inventory-flow')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-emerald-50 hover:text-emerald-800 rounded-md transition"
            >
              Menu & Stock
            </button>
            
            <button
              onClick={() => scrollToSection('faq')}
              className="block w-full text-left py-2 px-3 text-sm font-semibold text-slate-700 hover:bg-emerald-50 hover:text-emerald-800 rounded-md transition"
            >
              FAQ
            </button>
            <div className="pt-3 border-t border-emerald-100 flex flex-col gap-2">
              {isAuthenticated ? (
                <>
                  <button
                    onClick={() => navigate(dashboardPath)}
                    className="w-full py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-lg text-center shadow-xs transition"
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
                  className="w-full py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-bold rounded-lg text-center shadow-xs transition"
                >
                  Sign In
                </Link>
              )}
            </div>
          </div>
        )}
      </header>

      <main id="main-content" tabIndex={-1}>

      {/* ── EDITORIAL SPLIT HERO SECTION (WITH REAL RESTAURANT PHOTO) ────────── */}
      <section className="pt-10 pb-16 sm:pt-16 sm:pb-20 border-b border-emerald-100 bg-linear-to-b from-emerald-50/30 via-white to-white overflow-hidden">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="grid lg:grid-cols-12 gap-8 lg:gap-12 items-center">
            {/* Left Column: Headline, Narrative, and Actions */}
            <div className="lg:col-span-6 space-y-6 text-left">
              <div className="space-y-4">
                <h1 className="text-3xl sm:text-5xl lg:text-5xl font-black text-slate-900 tracking-tight leading-[1.14]">
                  Your menu, ready to scan.{' '}
                  <span className="text-emerald-600 block mt-1">Your counter, ready to serve.</span>
                </h1>

                <p className="text-base sm:text-lg text-slate-600 leading-relaxed max-w-xl font-normal">
                  Let guests browse your digital menu or order and pay from their phones. At the counter, your team can take cash, calculate change, and print receipts.
                </p>
              </div>

              {/* Action Buttons */}
              <div className="pt-2 flex flex-wrap items-center gap-3">
                {isAuthenticated ? (
                  <button
                    onClick={() => navigate(dashboardPath)}
                    className="inline-flex items-center gap-2 px-6 py-3 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-sm rounded-lg shadow-sm transition cursor-pointer"
                  >
                    <span>Open Restaurant Dashboard</span>
                    <ArrowRight className="w-4 h-4" />
                  </button>
                ) : (
                  <Link
                    to="/login"
                    className="inline-flex items-center gap-2 px-6 py-3 bg-emerald-600 hover:bg-emerald-700 text-white font-bold text-sm rounded-lg shadow-sm transition"
                  >
                    <span>Sign in to your restaurant</span>
                    <ArrowRight className="w-4 h-4" />
                  </Link>
                )}

                
              </div>

              {/* Core Feature Checkmarks */}
              <div className="pt-2 grid grid-cols-2 gap-y-2 gap-x-4 text-xs font-semibold text-slate-600">
                <span className="flex items-center gap-1.5">
                  <Check className="w-3.5 h-3.5 text-emerald-600 stroke-[2.5]" />
                  Reusable table QR standees
                </span>
                <span className="flex items-center gap-1.5">
                  <Check className="w-3.5 h-3.5 text-emerald-600 stroke-[2.5]" />
                  UPI & Cash payments
                </span>
                <span className="flex items-center gap-1.5">
                  <Check className="w-3.5 h-3.5 text-emerald-600 stroke-[2.5]" />
                  80mm thermal receipts
                </span>
                <span className="flex items-center gap-1.5">
                  <Check className="w-3.5 h-3.5 text-emerald-600 stroke-[2.5]" />
                  Real-time stock reservation
                </span>
              </div>
            </div>

            {/* Right Column: Hero Restaurant Photography (Optimized Local Asset) */}
            <div className="lg:col-span-6">
              <div className="relative rounded-2xl border-2 border-emerald-100 shadow-xl overflow-hidden bg-white">
                <img
                  src="/hero-cafe.jpg"
                  alt="Modern Indian quick-service café during lunch rush with guest scanning a table QR standee and staff serving at the counter"
                  className="w-full h-80 sm:h-96 lg:h-112 object-cover object-center "
                  loading="eager"
                  fetchPriority="high"
                />
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ── SECTION 1: GUEST SELF-SERVICE WORKFLOW ─────────────────────────── */}
      <section id="guest-flow" className="py-16 sm:py-24 border-b border-emerald-100 bg-white scroll-mt-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="max-w-3xl mb-12">
            <span className="text-xs font-bold text-emerald-600 uppercase tracking-wider">
              Guest Self-Service Flow
            </span>
            <h2 className="text-2xl sm:text-4xl font-black text-slate-900 tracking-tight mt-1.5">
              From table scan to kitchen collection without app downloads.
            </h2>
            <p className="text-slate-600 text-base mt-2">
              Guests use their regular phone camera to browse dishes, configure modifiers, and complete payment directly from their seats.
            </p>
          </div>

          <div className="grid lg:grid-cols-12 gap-8 items-center">
            {/* Left Steps Explanation */}
            <div className="lg:col-span-6 space-y-5">
              <div className="p-5 rounded-xl border border-emerald-100 bg-emerald-50/20 space-y-2">
                <div className="flex items-center gap-2.5">
                  <span className="w-6 h-6 rounded-full bg-emerald-600 text-white text-xs font-extrabold flex items-center justify-center">
                    1
                  </span>
                  <h3 className="font-extrabold text-slate-900 text-sm">
                    Scan Table QR Standee
                  </h3>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed pl-8.5">
                  Guests scan the permanent acrylic or wooden standee at their table with any smartphone camera. Opens your live digital menu instantly in their mobile browser—no app downloads, logins, or account creation required.
                </p>
              </div>

              <div className="p-5 rounded-xl border border-emerald-100 bg-emerald-50/20 space-y-2">
                <div className="flex items-center gap-2.5">
                  <span className="w-6 h-6 rounded-full bg-emerald-600 text-white text-xs font-extrabold flex items-center justify-center">
                    2
                  </span>
                  <h3 className="font-extrabold text-slate-900 text-sm">
                    Browse Dishes & Customize Modifiers
                  </h3>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed pl-8.5">
                  Guests view food photos, dietary tags (Veg / Non-veg), and descriptions. They can choose required or optional modifiers—such as spice levels, extra cheese, or drink sizes—with price updates calculated on the fly.
                </p>
              </div>

              <div className="p-5 rounded-xl border border-emerald-100 bg-emerald-50/20 space-y-2">
                <div className="flex items-center gap-2.5">
                  <span className="w-6 h-6 rounded-full bg-emerald-600 text-white text-xs font-extrabold flex items-center justify-center">
                    3
                  </span>
                  <h3 className="font-extrabold text-slate-900 text-sm">
                    Pay on Phone & Receive Digital Collection Token
                  </h3>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed pl-8.5">
                  Checkout connects securely via Razorpay (supporting UPI, Google Pay, PhonePe, and cards). Upon payment verification, stock locks concurrently to prevent overselling, and the guest receives an order confirmation with a unique collection token.
                </p>
              </div>

              <div className="p-5 rounded-xl border border-emerald-100 bg-emerald-50/20 space-y-2">
                <div className="flex items-center gap-2.5">
                  <span className="w-6 h-6 rounded-full bg-emerald-600 text-white text-xs font-extrabold flex items-center justify-center">
                    4
                  </span>
                  <h3 className="font-extrabold text-slate-900 text-sm">
                    Staff Handover with Camera Scanner
                  </h3>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed pl-8.5">
                  When the kitchen finishes the food, staff open the Collection Scanner on any phone or tablet camera. Scanning the diner’s barcode token verifies the order and marks it fulfilled—guaranteeing zero duplicate pickups during busy rushes.
                </p>
              </div>
            </div>

            {/* Right Visual: Real Phone UI Mockup */}
            <div className="lg:col-span-6 flex justify-center">
              <div className="w-full max-w-sm bg-white rounded-3xl border-4 border-slate-800 shadow-xl overflow-hidden">
                {/* Phone Top Notch Bar */}
                <div className="bg-slate-800 text-white px-5 py-2 flex items-center justify-between text-[11px] font-mono">
                  <span>9:41</span>
                  <span className="text-[10px] bg-slate-700 px-2 py-0.5 rounded-full">Dine-in Menu</span>
                  <span>5G • 100%</span>
                </div>

                {/* Restaurant Mobile Header */}
                <div className="p-4 bg-emerald-50/60 border-b border-emerald-100 flex items-center justify-between">
                  <div>
                    <h4 className="font-black text-slate-900 text-sm">Tablo Demo Café</h4>
                    <p className="text-[11px] text-emerald-800 font-semibold">Table 04 • Standee Scanned</p>
                  </div>
                  <span className="text-[10px] font-extrabold bg-emerald-600 text-white px-2 py-0.5 rounded">
                    Open
                  </span>
                </div>

                {/* Mobile Menu Items */}
                <div className="p-4 space-y-3 bg-white">
                  <div className="p-3 rounded-xl border border-slate-200 shadow-2xs space-y-1">
                    <div className="flex items-center justify-between">
                      <div className="flex items-center gap-1.5">
                        <span className="w-2.5 h-2.5 rounded-full bg-emerald-600 shrink-0"></span>
                        <span className="font-bold text-xs text-slate-900">Veg Sandwich</span>
                      </div>
                      <span className="font-extrabold text-xs text-slate-900">₹90.00</span>
                    </div>
                    <p className="text-[10px] text-slate-500">Fresh cucumber, tomato, mint spread on toasted bread</p>
                    <div className="pt-1 flex items-center justify-between">
                      <span className="text-[10px] text-emerald-700 font-semibold">1 in cart</span>
                      <span className="px-2.5 py-0.5 bg-emerald-100 text-emerald-800 font-bold text-[10px] rounded">
                        Added
                      </span>
                    </div>
                  </div>

                  <div className="p-3 rounded-xl border border-slate-200 shadow-2xs space-y-1">
                    <div className="flex items-center justify-between">
                      <div className="flex items-center gap-1.5">
                        <span className="w-2.5 h-2.5 rounded-full bg-red-600 shrink-0"></span>
                        <span className="font-bold text-xs text-slate-900">Chicken Shawarma</span>
                      </div>
                      <span className="font-extrabold text-xs text-slate-900">₹150.00</span>
                    </div>
                    <p className="text-[10px] text-slate-500">Grilled chicken, garlic sauce, fresh pickled cucumbers</p>
                    <div className="pt-1 flex items-center justify-between">
                      <span className="text-[10px] text-slate-400 font-medium">+ Extra Chicken (₹50)</span>
                      <span className="px-2.5 py-0.5 bg-emerald-600 text-white font-bold text-[10px] rounded shadow-xs">
                        + Add
                      </span>
                    </div>
                  </div>

                  {/* Payment Success Token Preview */}
                  <div className="p-3.5 rounded-xl bg-emerald-50 border border-emerald-200 space-y-2">
                    <div className="flex items-center justify-between text-xs font-bold text-emerald-950">
                      <span className="flex items-center gap-1 text-emerald-700">
                        <CheckCircle2 className="w-3.5 h-3.5 text-emerald-600" />
                        Razorpay Paid
                      </span>
                      <span>₹240.00</span>
                    </div>

                    <div className="bg-white p-2.5 rounded-lg border border-emerald-200 text-center space-y-1">
                      <span className="text-[10px] uppercase font-bold text-slate-400 tracking-wider block">
                        Kitchen Collection Token
                      </span>
                      <span className="font-mono text-xl font-black text-slate-900">#T-104</span>
                      <div className="pt-1 flex justify-center">
                        <div className="bg-slate-100 px-3 py-1 rounded text-[10px] font-mono text-slate-600 flex items-center gap-1">
                          <Scan className="w-3 h-3 text-emerald-600" />
                          <span>Show barcode to staff at counter</span>
                        </div>
                      </div>
                    </div>
                  </div>
                </div>

                {/* Phone Bottom Footer */}
                <div className="p-3 bg-slate-50 border-t border-slate-200 text-center text-[10px] text-slate-500">
                  Powered by Tablo • Contactless Self-Service
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ── SECTION 2: COUNTER CASH BILLING & RECEIPT REPRINTS ───────────────── */}
      <section id="counter-flow" className="py-16 sm:py-24 border-b border-emerald-100 bg-emerald-50/20 scroll-mt-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="max-w-3xl mb-12">
            <span className="text-xs font-bold text-emerald-600 uppercase tracking-wider">
              Walk-in Cash Sales
            </span>
            <h2 className="text-2xl sm:text-4xl font-black text-slate-900 tracking-tight mt-1.5">
              High-speed cashier POS with instant change calculation.
            </h2>
            <p className="text-slate-600 text-base mt-2">
              Designed specifically for busy walk-in counters, takeaway lines, and cashier registers. Complete transactions in three taps and print thermal receipts without mental math errors.
            </p>
          </div>

          {/* Full-Width Realistic Counter POS Interface */}
          <div className="bg-white rounded-2xl border border-emerald-200 shadow-md shadow-emerald-900/5 overflow-hidden">
            {/* POS Top Bar */}
            <div className="bg-emerald-50/50 px-5 py-3 border-b border-emerald-100 flex flex-wrap items-center justify-between gap-3 text-xs">
              <div className="flex items-center gap-3">
                <span className="font-extrabold text-slate-900">Tablo Demo Café</span>
                <span className="px-2 py-0.5 rounded bg-emerald-100 text-emerald-800 font-bold text-[11px]">
                  Walk-in Counter POS
                </span>
                <span className="text-slate-500 font-mono text-[11px]">Bill #CB-1048</span>
              </div>
              <div className="flex items-center gap-3 text-slate-500">
                <span className="font-medium">Cashier: Rohan K.</span>
                <span className="bg-white px-2 py-0.5 rounded border border-emerald-200 font-mono text-[10px] text-emerald-800">
                  Shortcut: Press / to search • F2 for new bill
                </span>
              </div>
            </div>

            {/* POS Main Grid */}
            <div className="grid md:grid-cols-12 divide-y md:divide-y-0 md:divide-x divide-emerald-100">
              {/* Left Catalog Area (7 cols) */}
              <div className="md:col-span-7 p-5 space-y-4 bg-emerald-50/10">
                {/* Search */}
                <div className="relative">
                  <Search className="w-3.5 h-3.5 text-slate-400 absolute left-3 top-2.5" />
                  <div className="w-full bg-white pl-9 pr-3 py-2 rounded-lg border border-slate-200 text-xs text-slate-600 flex items-center justify-between shadow-2xs">
                    <span>Search items (e.g. Shawarma, Cappuccino)...</span>
                    <kbd className="text-[10px] bg-slate-100 text-slate-500 px-1.5 py-0.5 rounded border border-slate-200 font-mono">
                      /
                    </kbd>
                  </div>
                </div>

                {/* Categories */}
                <div className="flex items-center gap-1.5 overflow-x-auto text-[11px] font-semibold pb-1">
                  <span className="px-3 py-1 bg-emerald-600 text-white rounded-md shrink-0 shadow-2xs">
                    All Items
                  </span>
                  <span className="px-3 py-1 bg-white text-slate-700 border border-slate-200 rounded-md shrink-0">
                    Hot Beverages
                  </span>
                  <span className="px-3 py-1 bg-white text-slate-700 border border-slate-200 rounded-md shrink-0">
                    Snacks
                  </span>
                  <span className="px-3 py-1 bg-white text-slate-700 border border-slate-200 rounded-md shrink-0">
                    Main Items
                  </span>
                  <span className="px-3 py-1 bg-white text-slate-700 border border-slate-200 rounded-md shrink-0">
                    Fresh Drinks
                  </span>
                </div>

                {/* Menu Tiles */}
                <div className="grid grid-cols-2 sm:grid-cols-3 gap-2.5 text-xs">
                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">Chicken Shawarma</p>
                    <p className="text-[10px] text-slate-500">Main Items</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹150</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>

                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">Veg Burger</p>
                    <p className="text-[10px] text-slate-500">Main Items</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹140</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>

                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">French Fries</p>
                    <p className="text-[10px] text-slate-500">Snacks</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹100</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>

                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">Cappuccino</p>
                    <p className="text-[10px] text-slate-500">Hot Beverages</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹80</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>

                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">Fresh Lime Juice</p>
                    <p className="text-[10px] text-slate-500">Fresh Drinks</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹60</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>

                  <div className="p-3 bg-white rounded-xl border border-slate-200 shadow-2xs hover:border-emerald-500 transition cursor-pointer">
                    <p className="font-bold text-slate-900 truncate">Mango Juice</p>
                    <p className="text-[10px] text-amber-700 font-semibold">Low stock: 3 left</p>
                    <div className="mt-2.5 flex items-center justify-between">
                      <span className="font-extrabold text-slate-900">₹100</span>
                      <span className="text-[10px] font-bold text-emerald-700 bg-emerald-50 px-2 py-0.5 rounded">
                        + Add
                      </span>
                    </div>
                  </div>
                </div>
              </div>

              {/* Right Order Ticket & Cash Math (5 cols) */}
              <div className="md:col-span-5 p-5 flex flex-col justify-between space-y-4 bg-white">
                <div className="space-y-3.5">
                  <div className="flex items-center justify-between pb-2.5 border-b border-emerald-100 text-xs">
                    <span className="font-extrabold text-slate-900">Active Bill (4 items)</span>
                    <span className="text-slate-500 font-medium">Customer: Walk-in</span>
                  </div>

                  {/* Line Items */}
                  <div className="space-y-2 text-xs">
                    <div className="flex items-start justify-between">
                      <div>
                        <p className="font-bold text-slate-900">1× Chicken Shawarma</p>
                        <p className="text-[10px] text-emerald-700 font-medium">+ Extra Chicken (₹50.00)</p>
                      </div>
                      <span className="font-mono font-semibold text-slate-800">₹200.00</span>
                    </div>

                    <div className="flex items-start justify-between">
                      <div>
                        <p className="font-bold text-slate-900">1× Veg Burger</p>
                        <p className="text-[10px] text-emerald-700 font-medium">+ Extra Cheese (₹30.00)</p>
                      </div>
                      <span className="font-mono font-semibold text-slate-800">₹170.00</span>
                    </div>

                    <div className="flex items-start justify-between">
                      <div>
                        <p className="font-bold text-slate-900">1× French Fries</p>
                        <p className="text-[10px] text-slate-500">Salted standard</p>
                      </div>
                      <span className="font-mono font-semibold text-slate-800">₹100.00</span>
                    </div>

                    <div className="flex items-start justify-between">
                      <div>
                        <p className="font-bold text-slate-900">1× Fresh Lime Juice</p>
                        <p className="text-[10px] text-slate-500">Chilled with mint</p>
                      </div>
                      <span className="font-mono font-semibold text-slate-800">₹60.00</span>
                    </div>
                  </div>

                  {/* Totals Calculation */}
                  <div className="pt-2 border-t border-slate-100 space-y-1 text-xs text-slate-600">
                    <div className="flex justify-between">
                      <span>Subtotal</span>
                      <span className="font-mono font-medium">₹530.00</span>
                    </div>
                    <div className="flex justify-between text-slate-500">
                      <span>GST (5%)</span>
                      <span className="font-mono">₹26.50</span>
                    </div>
                    <div className="flex justify-between text-sm font-black text-slate-900 pt-1.5 border-t border-slate-100">
                      <span>Total Bill</span>
                      <span className="font-mono text-base text-slate-900">₹556.50</span>
                    </div>
                  </div>

                  {/* Interactive Cash Calculation Widget */}
                  <div className="p-3.5 bg-emerald-50/60 rounded-xl border border-emerald-200 space-y-2">
                    <div className="flex items-center justify-between text-xs">
                      <span className="text-slate-700 font-bold">Cash Tendered:</span>
                      <div className="flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setDemoCashTendered(600)}
                          className={`px-2 py-0.5 rounded text-[10px] font-bold transition ${
                            demoCashTendered === 600 ? 'bg-emerald-600 text-white' : 'bg-white text-slate-600 border'
                          }`}
                        >
                          ₹600
                        </button>
                        <button
                          type="button"
                          onClick={() => setDemoCashTendered(1000)}
                          className={`px-2 py-0.5 rounded text-[10px] font-bold transition ${
                            demoCashTendered === 1000 ? 'bg-emerald-600 text-white' : 'bg-white text-slate-600 border'
                          }`}
                        >
                          ₹1,000
                        </button>
                        <span className="font-mono font-extrabold text-slate-900 text-sm ml-1">
                          ₹{demoCashTendered.toFixed(2)}
                        </span>
                      </div>
                    </div>

                    <div className="flex items-center justify-between pt-1.5 border-t border-emerald-200 text-xs">
                      <span className="font-extrabold text-emerald-950">Change Due:</span>
                      <span className="font-mono font-black text-emerald-600 text-lg">
                        ₹{demoChangeDue.toFixed(2)}
                      </span>
                    </div>
                  </div>
                </div>

                {/* Print & Past Receipt Lookup Actions */}
                <div className="space-y-2 pt-2">
                  <button
                    type="button"
                    className="w-full py-2.5 bg-emerald-600 hover:bg-emerald-700 text-white rounded-lg text-xs font-bold flex items-center justify-center gap-2 shadow-xs transition cursor-pointer"
                  >
                    <Printer className="w-3.5 h-3.5" />
                    <span>Complete Sale & Print 80mm Receipt</span>
                  </button>

                  <div className="p-2.5 bg-slate-50 rounded-lg border border-slate-200 flex items-center justify-between text-[11px] text-slate-600">
                    <div className="flex items-center gap-1.5">
                      <Receipt className="w-3.5 h-3.5 text-slate-500" />
                      <span>Past Bill Lookup (Order #CB-1048)</span>
                    </div>
                    <span className="text-emerald-700 font-bold hover:underline cursor-pointer">
                      Reprint Receipt
                    </span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      {/* ── SECTION 3: MENU & INVENTORY MANAGEMENT ─────────────────────────── */}
      <section id="inventory-flow" className="py-16 sm:py-24 border-b border-emerald-100 bg-white scroll-mt-16">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="max-w-3xl mb-12">
            <span className="text-xs font-bold text-emerald-600 uppercase tracking-wider">
              Catalog & Stock Control
            </span>
            <h2 className="text-2xl sm:text-4xl font-black text-slate-900 tracking-tight mt-1.5">
              Real-time stock reservation and daily sales visibility.
            </h2>
            <p className="text-slate-600 text-base mt-2">
              Staff update availability in seconds. When stock is low or sold out, Tablo reflects it immediately across both table QR codes and the cashier counter.
            </p>
          </div>

          <div className="grid lg:grid-cols-12 gap-8 items-start">
            {/* Left: Inventory Simulator */}
            <div className="lg:col-span-7 bg-white rounded-2xl border border-emerald-200 shadow-sm p-5 space-y-4">
              <div className="flex items-center justify-between pb-3 border-b border-slate-100">
                <div className="flex items-center gap-2">
                  <Store className="w-4 h-4 text-emerald-600" />
                  <span className="font-extrabold text-sm text-slate-900">Live Stock & Availability Management</span>
                </div>
                <span className="text-xs text-slate-500">Staff Workstation</span>
              </div>

              {/* Item Card 1: Interactive Stock Adjuster */}
              <div className="p-4 rounded-xl border border-emerald-200 bg-emerald-50/20 space-y-3">
                <div className="flex items-center justify-between">
                  <div>
                    <h4 className="font-bold text-xs sm:text-sm text-slate-900">Chicken Shawarma</h4>
                    <p className="text-[11px] text-slate-500">Threshold: 5 units • Main Category</p>
                  </div>
                  <span
                    className={`px-2.5 py-0.5 rounded text-[11px] font-bold ${
                      demoStockQty > 5
                        ? 'bg-emerald-100 text-emerald-800'
                        : demoStockQty > 0
                        ? 'bg-amber-100 text-amber-800'
                        : 'bg-red-100 text-red-800'
                    }`}
                  >
                    {demoStockQty > 5 ? 'In Stock' : demoStockQty > 0 ? 'Low Stock' : 'Out of Stock'}
                  </span>
                </div>

                <div className="flex items-center justify-between pt-2 border-t border-emerald-100/60">
                  <div className="flex items-center gap-2">
                    <span className="text-xs text-slate-600 font-medium">Quantity Available:</span>
                    <div className="flex items-center gap-1">
                      <button
                        type="button"
                        onClick={() => setDemoStockQty((q) => Math.max(0, q - 1))}
                        className="w-7 h-7 flex items-center justify-center rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 cursor-pointer font-bold"
                      >
                        <Minus className="w-3 h-3" />
                      </button>
                      <span className="w-10 text-center font-mono font-bold text-slate-900 text-xs">
                        {demoStockQty}
                      </span>
                      <button
                        type="button"
                        onClick={() => setDemoStockQty((q) => q + 1)}
                        className="w-7 h-7 flex items-center justify-center rounded bg-white border border-slate-300 hover:bg-slate-50 text-slate-700 cursor-pointer font-bold"
                      >
                        <Plus className="w-3 h-3" />
                      </button>
                    </div>
                  </div>

                  <span className="text-[11px] text-slate-500 font-medium">
                    Auto-deducts on payment
                  </span>
                </div>
              </div>

              {/* Item Card 2: 86'd Quick Toggle */}
              <div className="p-4 rounded-xl border border-slate-200 bg-white space-y-3">
                <div className="flex items-center justify-between">
                  <div>
                    <h4 className="font-bold text-xs sm:text-sm text-slate-900">Cappuccino</h4>
                    <p className="text-[11px] text-slate-500">Hot Beverages Category</p>
                  </div>
                  <span
                    className={`px-2.5 py-0.5 rounded text-[11px] font-bold ${
                      demoItemAvailable ? 'bg-emerald-100 text-emerald-800' : 'bg-slate-100 text-slate-600'
                    }`}
                  >
                    {demoItemAvailable ? 'Available' : '86’d (Hidden from Guests)'}
                  </span>
                </div>

                <div className="flex items-center justify-between pt-2 border-t border-slate-100">
                  <span className="text-xs text-slate-600">Availability Switch:</span>
                  <button
                    type="button"
                    onClick={() => setDemoItemAvailable((v) => !v)}
                    className={`px-3 py-1 rounded text-xs font-bold flex items-center gap-1.5 transition cursor-pointer ${
                      demoItemAvailable
                        ? 'bg-emerald-600 text-white'
                        : 'bg-slate-200 text-slate-700 hover:bg-slate-300'
                    }`}
                  >
                    <ToggleRight className="w-4 h-4" />
                    <span>{demoItemAvailable ? 'Item Active' : 'Mark Sold Out'}</span>
                  </button>
                </div>
              </div>
            </div>

            {/* Right: Accurate Sales Reporting & Accounting Export */}
            <div className="lg:col-span-5 space-y-5">
              <div className="p-5 rounded-2xl border border-emerald-100 bg-emerald-50/30 space-y-3">
                <div className="flex items-center gap-2 text-emerald-800 font-bold text-sm">
                  <BarChart3 className="w-4 h-4 text-emerald-600" />
                  <span>Verified Sales Visibility</span>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed">
                  Tablo breaks down daily revenue strictly by recorded payment gateway (Cash tendered vs Razorpay online) and order channel (Table QR vs Counter Billing).
                </p>
                <div className="grid grid-cols-2 gap-2 pt-1 text-xs">
                  <div className="p-2.5 bg-white rounded-lg border border-emerald-100">
                    <span className="text-[10px] text-slate-400 font-semibold block">Cash at Counter</span>
                    <span className="font-mono font-bold text-slate-900">Recorded by cashier</span>
                  </div>
                  <div className="p-2.5 bg-white rounded-lg border border-emerald-100">
                    <span className="text-[10px] text-slate-400 font-semibold block">Online Razorpay</span>
                    <span className="font-mono font-bold text-slate-900">Verified by gateway</span>
                  </div>
                </div>
              </div>

              <div className="p-5 rounded-2xl border border-emerald-100 bg-white space-y-3">
                <div className="flex items-center gap-2 text-slate-900 font-bold text-sm">
                  <FileSpreadsheet className="w-4 h-4 text-emerald-600" />
                  <span>Bookkeeping Spreadsheet Export</span>
                </div>
                <p className="text-xs text-slate-600 leading-relaxed">
                  Export any selected date range directly into Excel format (.xlsx) with order IDs, payment methods, net amounts, and timestamps for seamless handover to your accountant.
                </p>
                <p className="text-[11px] text-slate-400 font-medium">
                  * Tablo is focused on floor operations and sales tracking; it is not a general-ledger accounting or forecasting system.
                </p>
              </div>
            </div>
          </div>
        </div>
      </section>


      {/* ── SECTION 5: OPERATIONS FAQ ───────────────────────────────────────── */}
      <section id="faq" className="py-16 sm:py-24 border-b border-emerald-100 bg-white scroll-mt-16">
        <div className="max-w-3xl mx-auto px-4 sm:px-6 lg:px-8">
          <div className="text-center space-y-2 mb-10">
            <span className="text-xs font-bold text-emerald-600 uppercase tracking-wider">
              Frequently Asked Questions
            </span>
            <h2 className="text-2xl sm:text-3xl font-black text-slate-900 tracking-tight">
              Straightforward answers about daily operations.
            </h2>
          </div>

          <div className="space-y-2.5">
            {faqs.map((faq, idx) => {
              const isOpen = openFaqIndex === idx;
              return (
                <div
                  key={idx}
                  className="bg-white rounded-xl border border-emerald-100 overflow-hidden shadow-2xs hover:border-emerald-200 transition"
                >
                  <button
                    type="button"
                    onClick={() => setOpenFaqIndex(isOpen ? null : idx)}
                    className="w-full p-4 text-left flex justify-between items-center gap-4 cursor-pointer hover:bg-emerald-50/40 transition"
                  >
                    <span className="text-xs sm:text-sm font-bold text-slate-900">{faq.q}</span>
                    <span className="text-emerald-600 shrink-0">
                      {isOpen ? <ChevronUp className="w-4 h-4" /> : <ChevronDown className="w-4 h-4" />}
                    </span>
                  </button>
                  {isOpen && (
                    <div className="px-4 pb-4 pt-1 text-xs text-slate-600 leading-relaxed border-t border-emerald-50">
                      {faq.a}
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      </section>

      {/* ── BOTTOM CTA ─────────────────────────────────────────────────────── */}
      <section className="py-16 max-w-7xl mx-auto px-4 sm:px-6 lg:px-8">
        <div className="bg-emerald-700 rounded-2xl p-8 sm:p-12 text-center text-white shadow-lg shadow-emerald-900/10">
          <div className="max-w-xl mx-auto space-y-4">
            <h2 className="text-2xl sm:text-3xl font-black tracking-tight">
              Ready to simplify your dining room and counter operations?
            </h2>
            <p className="text-emerald-100 text-xs sm:text-sm leading-relaxed">
              Sign in to your restaurant dashboard or contact us about setting up Tablo.
            </p>
            <div className="pt-2 flex flex-wrap justify-center gap-3">
              {isAuthenticated ? (
                <button
                  onClick={() => navigate(dashboardPath)}
                  className="inline-flex items-center gap-2 px-6 py-3 bg-white hover:bg-emerald-50 text-emerald-800 font-extrabold text-xs rounded-lg shadow-md transition cursor-pointer"
                >
                  <span>Go to Dashboard</span>
                  <ArrowRight className="w-4 h-4" />
                </button>
              ) : (
                <>
                  <Link
                    to="/login"
                    className="inline-flex items-center gap-2 px-6 py-3 bg-white hover:bg-emerald-50 text-emerald-800 font-extrabold text-xs rounded-lg shadow-md transition"
                  >
                    <span>Sign In to Tablo</span>
                    <ArrowRight className="w-4 h-4" />
                  </Link>
                  <a
                    href="mailto:sales@tablo.app?subject=Tablo%20Setup%20Inquiry"
                    className="inline-flex items-center gap-2 px-6 py-3 bg-emerald-800 hover:bg-emerald-900 text-white font-extrabold text-xs rounded-lg transition"
                  >
                    <Mail className="w-4 h-4" />
                    <span>Contact Sales</span>
                  </a>
                </>
              )}
            </div>
          </div>
        </div>
      </section>

      {/* ── FOOTER ─────────────────────────────────────────────────────────── */}
      </main>

      <footer className="mt-auto border-t border-emerald-100 bg-white py-6 text-xs text-slate-500">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 flex flex-col sm:flex-row items-center justify-between gap-4">
          <div className="flex items-center gap-2">
            <img src="/logo.png" alt="Tablo" className="h-6 w-auto object-contain" />
            <span className="text-slate-500">— Restaurant Operations Platform</span>
          </div>

          <div className="flex items-center gap-6 text-slate-600 font-semibold">
            <Link to="/login" className="hover:text-emerald-600 transition">
              Staff Sign In
            </Link>
            
            <button
              onClick={() => window.scrollTo({ top: 0, behavior: 'smooth' })}
              className="hover:text-emerald-600 transition cursor-pointer"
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
