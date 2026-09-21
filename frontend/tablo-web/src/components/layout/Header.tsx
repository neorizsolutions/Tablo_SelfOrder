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
    <header className="h-16 bg-white border-b border-gray-200 px-4 sm:px-6 flex items-center justify-between sticky top-0 z-20 shadow-sm">
      {/* Left: Mobile menu toggle + Page title */}
      <div className="flex items-center gap-3">
        <button
          onClick={onToggleMobileMenu}
          className="md:hidden text-gray-500 hover:text-gray-900 p-2 rounded-lg hover:bg-gray-100 focus:outline-none"
          aria-label="Open navigation menu"
        >
          <Menu className="w-5 h-5" />
        </button>
        <h2 className="text-base sm:text-lg font-bold text-gray-900 tracking-tight">{title}</h2>
      </div>

      {/* Right: Restaurant context + User Menu Dropdown */}
      <div className="flex items-center gap-3">
        {/* Restaurant Context badge */}
        {tenant && (
          <div className="hidden sm:flex items-center gap-2 px-3 py-1.5 rounded-full bg-green-50 border border-green-100 text-xs text-gray-700">
            <Building2 className="w-3.5 h-3.5 text-green-600" />
            <span className="font-semibold text-gray-900">{tenant.name}</span>
          </div>
        )}

        {/* User profile dropdown */}
        <div className="relative" ref={dropdownRef}>
          <button
            onClick={() => setDropdownOpen(prev => !prev)}
            className="flex items-center gap-2.5 p-1.5 sm:px-3 sm:py-1.5 rounded-lg hover:bg-gray-50 transition-colors focus:outline-none focus:ring-2 focus:ring-green-500/50 border border-transparent hover:border-gray-200"
          >
            <Avatar name={user?.name || user?.email || 'User'} size="sm" />
            <div className="hidden md:flex flex-col text-left">
              <span className="text-xs font-semibold text-gray-900 leading-none">
                {user?.name || user?.email}
              </span>
              <span className="text-[10px] text-gray-500 mt-0.5">{user?.role}</span>
            </div>
            <ChevronDown className={`w-4 h-4 text-gray-400 transition-transform duration-200 ${dropdownOpen ? 'rotate-180' : ''}`} />
          </button>

          {/* Dropdown Menu */}
          {dropdownOpen && (
            <div className="absolute right-0 mt-2 w-64 bg-white border border-gray-200 rounded-xl shadow-lg py-2 z-50 animate-in fade-in slide-in-from-top-2 duration-150">
              <div className="px-4 py-3 border-b border-gray-100">
                <p className="text-xs font-bold text-gray-900 truncate">{user?.name}</p>
                <p className="text-xs text-gray-500 truncate mt-0.5">{user?.email}</p>
                <div className="flex items-center gap-2 mt-2">
                  <Badge variant="green" size="sm">
                    {user?.role}
                  </Badge>
                  {tenant && (
                    <span className="text-[11px] text-gray-500 truncate">
                      {tenant.name}
                    </span>
                  )}
                </div>
              </div>

              <div className="px-2 py-1">
                <div className="px-3 py-2 text-xs text-gray-500 flex items-center gap-2">
                  <ShieldCheck className="w-4 h-4 text-green-500" />
                  <span>Authenticated Session</span>
                </div>
              </div>

              <div className="border-t border-gray-100 pt-1 px-2">
                <button
                  onClick={() => {
                    setDropdownOpen(false);
                    logout();
                  }}
                  className="w-full flex items-center gap-2.5 px-3 py-2 text-xs font-medium text-red-600 hover:bg-red-50 rounded-lg transition-colors"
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
