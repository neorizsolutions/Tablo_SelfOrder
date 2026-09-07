import React, { useState } from 'react';
import { Sidebar } from './Sidebar';
import { Header } from './Header';

export interface AppShellProps {
  children: React.ReactNode;
  title?: string;
}

export const AppShell: React.FC<AppShellProps> = ({ children, title = 'Dashboard' }) => {
  const [mobileMenuOpen, setMobileMenuOpen] = useState(false);

  return (
    <div className="min-h-screen bg-slate-950 print:bg-white text-slate-100 print:text-black flex flex-col md:flex-row antialiased selection:bg-amber-500 selection:text-slate-950">
      {/* Sidebar */}
      <div className="print:hidden">
        <Sidebar isOpen={mobileMenuOpen} onClose={() => setMobileMenuOpen(false)} />
      </div>

      {/* Main Content Workspace */}
      <div className="flex-1 flex flex-col min-w-0 min-h-screen overflow-x-hidden">
        <div className="print:hidden">
          <Header title={title} onToggleMobileMenu={() => setMobileMenuOpen(prev => !prev)} />
        </div>
        <main className="flex-1 p-4 sm:p-6 md:p-8 max-w-7xl w-full mx-auto print:p-0 print:max-w-none">{children}</main>
      </div>
    </div>
  );
};
