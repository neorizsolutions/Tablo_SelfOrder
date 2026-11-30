import React from 'react';
import { NavLink } from 'react-router-dom';
import {
  LayoutDashboard,
  Utensils,
  ShoppingBag,
  Scan,
  BarChart3,
  Settings,
  LifeBuoy,
  UserCheck,
  LogOut,
  Shield,
  Building,
  Building2,
  X,
  QrCode,
  Banknote,
    Layers,
} from 'lucide-react';
import { useAuth } from '../../features/auth/hooks/useAuth';
import { Avatar } from '../ui/Avatar';
import { Badge } from '../ui/Badge';

export interface NavItemConfig {
  label: string;
  path: string;
  icon: React.ReactNode;
  isImplemented?: boolean; // if false, shows 'Soon' badge
  roles?: string[]; // if empty/undefined, visible to all
  requiredModule?: string;
  requiredPermission?: string;
}

const NAV_ITEMS: NavItemConfig[] = [
  {
    label: 'Dashboard',
    path: '/dashboard',
    icon: <LayoutDashboard className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff'],
  },
  {
    label: 'Counter Billing',
    path: '/counter-billing',
    icon: <Banknote className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff', 'Cashier'],
    requiredModule: 'CounterBilling',
    requiredPermission: 'order.create',
  },
  {
    label: 'Orders',
    path: '/orders',
    icon: <ShoppingBag className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff'],
    requiredModule: 'OnlineOrdering',
  },
  {
    label: 'Collection Scanner',
    path: '/scanner',
    icon: <Scan className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff'],
    requiredModule: 'CollectionScanner',
  },
  {
    label: 'Menu Management',
    path: '/menu',
    icon: <Utensils className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin'],
  },
  {
    label: 'Digital Menu',
    path: '/digital-menu',
    icon: <QrCode className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin'],
    requiredModule: 'DigitalMenu',
  },
  {
    label: 'Stock Availability',
    path: '/stock',
    icon: <Layers className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff'],
  },
  {
    label: 'Reports',
    path: '/reports',
    icon: <BarChart3 className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin'],
    requiredModule: 'Reports',
    requiredPermission: 'reports.view',
  },
  {
    label: 'Profile',
    path: '/profile',
    icon: <UserCheck className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin'],
  },
  {
    label: 'Support',
    path: '/support',
    icon: <LifeBuoy className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin', 'Staff', 'Cashier', 'Waiter', 'Kitchen', 'SupportAgent'],
  },
  {
    label: 'Settings',
    path: '/settings',
    icon: <Settings className="w-4 h-4" />,
    isImplemented: true,
    roles: ['RestaurantOwner', 'Manager', 'Admin'],
  },

  {
    label: 'Dashboard',
    path: '/platform/dashboard',
    icon: <LayoutDashboard className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Restaurants',
    path: '/platform/restaurants',
    icon: <Building className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Needs Attention',
    path: '/platform/attention',
    icon: <Shield className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Renewals',
    path: '/platform/renewals',
    icon: <Banknote className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Tablo Billing',
    path: '/platform/billing',
    icon: <Banknote className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Business Reports',
    path: '/platform/business-reports',
    icon: <BarChart3 className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Support',
    path: '/platform/support',
    icon: <LifeBuoy className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
  {
    label: 'Logs',
    path: '/platform/audit-logs',
    icon: <Shield className="w-4 h-4" />,
    isImplemented: true,
    roles: ['PlatformAdmin'],
  },
];

export interface SidebarProps {
  isOpen: boolean;
  onClose: () => void;
}

export const Sidebar: React.FC<SidebarProps> = ({ isOpen, onClose }) => {
  const { user, tenant, logout } = useAuth();

  const userRole = user?.role || 'RestaurantOwner';

  // Filter items based on role-aware foundation and module entitlements
  const modules = user?.enabledModules ?? tenant?.enabledModules ?? [];
  const menuOnly = modules.includes('DigitalMenu') && !modules.some(module => ['OnlineOrdering', 'CounterBilling', 'Reports'].includes(module));
  const filteredNavItems = NAV_ITEMS.filter(item => {
    if (menuOnly && item.path === "/stock") return false;
    if (item.roles && item.roles.length > 0 && !item.roles.includes(userRole)) {
      return false;
    }
    if (userRole === 'PlatformAdmin') return true;
    if (item.requiredPermission) {
      if (!user?.permissions || !user.permissions.includes(item.requiredPermission)) {
        return false;
      }
    }
    if (item.requiredModule) {
      const enabledModules = user?.enabledModules ?? tenant?.enabledModules;
      if (enabledModules) {
        if (!enabledModules.includes(item.requiredModule)) {
          return false;
        }
        if (item.requiredModule === 'CollectionScanner' && !enabledModules.includes('OnlineOrdering')) {
          return false;
        }
      }
    }
    return true;
  });

  const content = (
    <aside className="w-64 h-full bg-white border-r border-gray-200 flex flex-col justify-between select-none">
      {/* Header / Brand */}
      <div>
        <div className="h-16 px-6 flex items-center justify-between border-b border-gray-100">
          <div className="flex items-center">
            <img src="/logo.png" alt="TABLO" className="w-[120px] h-auto object-contain" />
          </div>

          {/* Close button for mobile */}
          <button
            onClick={onClose}
            className="md:hidden text-gray-400 hover:text-gray-900 p-1.5 rounded-lg hover:bg-gray-100"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        {/* Restaurant Banner if available */}
        {tenant && userRole !== 'PlatformAdmin' && (
          <div className="mx-4 mt-4 p-3 bg-gray-50 rounded-lg border border-gray-200 flex items-center gap-2.5">
            <Building2 className="w-4 h-4 text-green-600 shrink-0" />
            <div className="truncate">
              <p className="text-xs font-semibold text-gray-900 truncate">{tenant.name}</p>
              <p className="text-[10px] text-gray-500 font-medium">Restaurant</p>
            </div>
          </div>
        )}
        
        {userRole === 'PlatformAdmin' && (
          <div className="mx-4 mt-4 p-3 bg-gray-900 rounded-lg border border-gray-800 flex items-center gap-2.5 shadow-sm">
            <Shield className="w-4 h-4 text-gray-300" />
            <div className="truncate">
              <p className="text-xs font-semibold text-white truncate">Super Admin</p>
              <p className="text-[10px] text-gray-400 font-medium tracking-wider uppercase">Administration</p>
            </div>
          </div>
        )}

        {/* Navigation items */}
        <nav className="px-3 py-4 space-y-1">
          <p className="px-3 pb-2 text-[10px] font-bold text-gray-400 tracking-wider uppercase">
            Navigation
          </p>
          {filteredNavItems.map(item => (
            <NavLink
              key={item.path}
              to={item.path}
              onClick={() => {
                if (window.innerWidth < 768) onClose();
              }}
              className={({ isActive }) =>
                `flex items-center justify-between px-3 py-2.5 rounded-lg text-sm font-medium transition-all group relative ${
                  isActive
                    ? 'bg-green-50 text-green-700 font-bold shadow-sm'
                    : 'text-gray-600 hover:text-gray-900 hover:bg-gray-50/80'
                }`
              }
            >
              {({ isActive }) => (
                <>
                  {/* Subtle active left border */}
                  {isActive && (
                    <div className="absolute left-0 top-1/2 -translate-y-1/2 w-1 h-5 bg-green-500 rounded-r-full" />
                  )}
                  <div className="flex items-center gap-3">
                    <span className={`transition-transform ${isActive ? 'text-green-600' : 'text-gray-400 group-hover:text-gray-600 group-hover:scale-110'}`}>
                      {item.icon}
                    </span>
                    <span>{item.label}</span>
                  </div>
                  {!item.isImplemented && (
                    <Badge variant="slate" size="sm" className="text-[9px] opacity-70">
                      Soon
                    </Badge>
                  )}
                </>
              )}
            </NavLink>
          ))}
        </nav>
      </div>

      {/* User Section at bottom */}
      <div className="p-4 border-t border-gray-200 bg-gray-50">
        <div className="flex items-center justify-between gap-3">
          <div className="flex items-center gap-3 min-w-0">
            <Avatar name={user?.name || user?.email || 'User'} size="md" />
            <div className="min-w-0">
              <p className="text-sm font-semibold text-gray-900 truncate leading-snug">
                {userRole === 'PlatformAdmin' ? 'Super Admin' : user?.name || 'User'}
              </p>
              <p className="text-xs text-gray-500 truncate">{userRole === 'PlatformAdmin' ? 'Super Admin' : user?.role || 'Staff'}</p>
            </div>
          </div>
          <button
            onClick={() => logout()}
            title="Log out"
            className="text-gray-400 hover:text-red-600 p-2 rounded-lg hover:bg-red-50 transition-colors"
          >
            <LogOut className="w-4 h-4" />
          </button>
        </div>
      </div>
    </aside>
  );

  return (
    <>
      {/* Desktop sidebar */}
      <div className="hidden md:block h-screen sticky top-0 z-30">{content}</div>

      {/* Mobile drawer overlay */}
      {isOpen && (
        <div className="fixed inset-0 z-50 md:hidden flex">
          <div
            className="fixed inset-0 bg-gray-900/40 backdrop-blur-sm transition-opacity"
            onClick={onClose}
          />
          <div className="relative z-10">{content}</div>
        </div>
      )}
    </>
  );
};
