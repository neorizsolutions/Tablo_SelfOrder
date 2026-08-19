import React, { useState, useRef, useEffect } from 'react';
import { Menu, ChevronDown, LogOut, Building2, ShieldCheck } from 'lucide-react';
import { useAuth } from '../../features/auth/hooks/useAuth';
import { Avatar } from '../ui/Avatar';
import { Badge } from '../ui/Badge';

export interface HeaderProps {
  title?: string;
  onToggleMobileMenu: () => void;
}

export const Header: React.FC<HeaderProps> = ({ title = 'Dashboard', onToggleMobileMenu }) => {
  const { user, tenant, logout } = useAuth();
  const [dropdownOpen, setDropdownOpen] = useState(false);
  const dropdownRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (dropdownRef.current && !dropdownRef.current.contains(event.target as Node)) {
        setDropdownOpen(false);
      }
    };
    document.addEventListener('mousedown', handleClickOutside);
    return () => document.removeEventListener('mousedown', handleClickOutside);
  }, []);

  return (
    <header className="h-16 bg-slate-900/60 border-b border-slate-800/80 backdrop-blur-md px-4 sm:px-6 flex items-center justify-between sticky top-0 z-20">
      {/* Left: Mobile menu toggle + Page title */}
      <div className="flex items-center gap-3">
        <button
          onClick={onToggleMobileMenu}
          className="md:hidden text-slate-400 hover:text-slate-200 p-2 rounded-lg hover:bg-slate-800 focus:outline-none"
          aria-label="Open navigation menu"
        >
          <Menu className="w-5 h-5" />
        </button>
        <h2 className="text-base sm:text-lg font-bold text-slate-100 tracking-tight">{title}</h2>
      </div>

      {/* Right: Restaurant context + User Menu Dropdown */}
      <div className="flex items-center gap-3">
        {/* Restaurant Context badge */}
        {tenant && (
          <div className="hidden sm:flex items-center gap-2 px-3 py-1.5 rounded-full bg-slate-800/60 border border-slate-700/60 text-xs text-slate-300">
            <Building2 className="w-3.5 h-3.5 text-amber-400" />
            <span className="font-semibold text-slate-200">{tenant.name}</span>
          </div>
        )}

        {/* User profile dropdown */}
        <div className="relative" ref={dropdownRef}>
          <button
            onClick={() => setDropdownOpen(prev => !prev)}
            className="flex items-center gap-2.5 p-1.5 sm:px-3 sm:py-1.5 rounded-lg hover:bg-slate-800/80 transition-colors focus:outline-none border border-transparent hover:border-slate-700/60"
          >
            <Avatar name={user?.name || user?.email || 'User'} size="sm" />
            <div className="hidden md:flex flex-col text-left">
              <span className="text-xs font-semibold text-slate-200 leading-none">
                {user?.name || user?.email}
              </span>
              <span className="text-[10px] text-slate-400 mt-0.5">{user?.role}</span>
            </div>
            <ChevronDown className={`w-4 h-4 text-slate-400 transition-transform duration-200 ${dropdownOpen ? 'rotate-180' : ''}`} />
          </button>

          {/* Dropdown Menu */}
          {dropdownOpen && (
            <div className="absolute right-0 mt-2 w-64 bg-slate-900 border border-slate-800 rounded-xl shadow-2xl py-2 z-50 animate-in fade-in slide-in-from-top-2 duration-150">
              <div className="px-4 py-3 border-b border-slate-800/80">
                <p className="text-xs font-bold text-slate-200 truncate">{user?.name}</p>
                <p className="text-xs text-slate-400 truncate mt-0.5">{user?.email}</p>
                <div className="flex items-center gap-2 mt-2">
                  <Badge variant="amber" size="sm">
                    {user?.role}
                  </Badge>
                  {tenant && (
                    <span className="text-[11px] text-slate-400 truncate">
                      {tenant.name}
                    </span>
                  )}
                </div>
              </div>

              <div className="px-2 py-1">
                <div className="px-3 py-2 text-xs text-slate-400 flex items-center gap-2">
                  <ShieldCheck className="w-4 h-4 text-emerald-400" />
                  <span>Authenticated Session</span>
                </div>
              </div>

              <div className="border-t border-slate-800/80 pt-1 px-2">
                <button
                  onClick={() => {
                    setDropdownOpen(false);
                    logout();
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 text-xs font-medium text-rose-400 hover:bg-rose-500/10 rounded-lg transition-colors"
                >
                  <LogOut className="w-4 h-4" />
                  Sign Out
                </button>
              </div>
            </div>
          )}
        </div>
      </div>
    </header>
  );
};
