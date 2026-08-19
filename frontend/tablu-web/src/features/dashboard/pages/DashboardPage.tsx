import React from 'react';
import { useAuth } from '../../auth/hooks/useAuth';
import { AppShell } from '../../../components/layout/AppShell';
import { Card, CardHeader, CardTitle, CardDescription, CardContent } from '../../../components/ui/Card';
import { Badge } from '../../../components/ui/Badge';
import {
  ShoppingBag,
  IndianRupee,
  Table2,
  Utensils,
  ChefHat,
  Users,
  BarChart3,
  Building2,
  Shield,
  Clock,
} from 'lucide-react';

export const DashboardPage: React.FC = () => {
  const { user, tenant } = useAuth();

  return (
    <AppShell title="Dashboard">
      <div className="space-y-6">
        {/* Welcome Banner */}
        <div className="bg-gradient-to-r from-amber-500/10 via-slate-900 to-slate-900 border border-amber-500/20 rounded-2xl p-6 sm:p-8 flex flex-col md:flex-row items-start md:items-center justify-between gap-4">
          <div>
            <div className="flex items-center gap-2 mb-2">
              <Badge variant="amber" size="sm">
                {user?.role || 'Staff'}
              </Badge>
              {tenant && (
                <span className="text-xs text-slate-400 flex items-center gap-1 font-medium">
                  <Building2 className="w-3.5 h-3.5 text-amber-400" />
                  {tenant.name}
                </span>
              )}
            </div>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-slate-100 tracking-tight">
              Welcome back, {user?.name || 'User'}!
            </h1>
            <p className="text-sm text-slate-400 mt-1 max-w-xl">
              Tablu Management Dashboard. Your restaurant environment and authentication foundation are active.
            </p>
          </div>

          <div className="flex items-center gap-3 bg-slate-950/60 p-3.5 rounded-xl border border-slate-800 shrink-0">
            <div className="w-3 h-3 rounded-full bg-emerald-500 animate-pulse" />
            <div>
              <p className="text-xs font-semibold text-slate-200">Backend System Online</p>
              <p className="text-[10px] text-slate-400 font-mono">v1.0 • Connected</p>
            </div>
          </div>
        </div>

        {/* Real-time KPI Cards (Data marked as Not available / Coming soon per backend state) */}
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 sm:gap-6">
          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-medium text-slate-400">Today's Revenue</span>
              <div className="p-2 bg-amber-500/10 rounded-lg text-amber-400">
                <IndianRupee className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-bold text-slate-300">—</div>
              <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                <Clock className="w-3 h-3" /> Revenue analytics coming soon
              </p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-medium text-slate-400">Active Orders</span>
              <div className="p-2 bg-sky-500/10 rounded-lg text-sky-400">
                <ShoppingBag className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-bold text-slate-300">—</div>
              <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                <Clock className="w-3 h-3" /> Live orders coming soon
              </p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-medium text-slate-400">Table Occupancy</span>
              <div className="p-2 bg-emerald-500/10 rounded-lg text-emerald-400">
                <Table2 className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-bold text-slate-300">—</div>
              <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                <Clock className="w-3 h-3" /> Tables module coming soon
              </p>
            </CardContent>
          </Card>

          <Card>
            <CardHeader className="pb-2 border-none mb-0">
              <span className="text-xs font-medium text-slate-400">Active Menu Items</span>
              <div className="p-2 bg-purple-500/10 rounded-lg text-purple-400">
                <Utensils className="w-5 h-5" />
              </div>
            </CardHeader>
            <CardContent>
              <div className="text-2xl font-bold text-slate-300">—</div>
              <p className="text-xs text-slate-500 mt-1 flex items-center gap-1">
                <Clock className="w-3 h-3" /> Menu management coming soon
              </p>
            </CardContent>
          </Card>
        </div>

        {/* User Session & System Details Card */}
        <div className="grid grid-cols-1 md:grid-cols-3 gap-6">
          <Card className="md:col-span-2">
            <CardHeader>
              <div>
                <CardTitle>Authenticated Account Information</CardTitle>
                <CardDescription>Verified details returned from backend /auth/me</CardDescription>
              </div>
            </CardHeader>
            <CardContent className="space-y-4">
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div className="p-3.5 bg-slate-950/60 rounded-xl border border-slate-800">
                  <span className="text-xs text-slate-500 font-mono block">Full Name</span>
                  <span className="text-sm font-semibold text-slate-200">{user?.name || '—'}</span>
                </div>
                <div className="p-3.5 bg-slate-950/60 rounded-xl border border-slate-800">
                  <span className="text-xs text-slate-500 font-mono block">Email Address</span>
                  <span className="text-sm font-semibold text-slate-200">{user?.email || '—'}</span>
                </div>
                <div className="p-3.5 bg-slate-950/60 rounded-xl border border-slate-800">
                  <span className="text-xs text-slate-500 font-mono block">Assigned Role</span>
                  <span className="text-sm font-semibold text-amber-400">{user?.role || '—'}</span>
                </div>
                <div className="p-3.5 bg-slate-950/60 rounded-xl border border-slate-800">
                  <span className="text-xs text-slate-500 font-mono block">Restaurant / Tenant</span>
                  <span className="text-sm font-semibold text-slate-200">{user?.restaurantName || '—'}</span>
                </div>
              </div>

              {/* Permissions */}
              {user?.permissions && user.permissions.length > 0 && (
                <div>
                  <span className="text-xs font-semibold text-slate-400 block mb-2">
                    Active Permissions ({user.permissions.length})
                  </span>
                  <div className="flex flex-wrap gap-1.5">
                    {user.permissions.map(perm => (
                      <Badge key={perm} variant="slate" size="sm">
                        {perm}
                      </Badge>
                    ))}
                  </div>
                </div>
              )}
            </CardContent>
          </Card>

          {/* Module Roadmap Status */}
          <Card>
            <CardHeader>
              <div>
                <CardTitle>Platform Modules</CardTitle>
                <CardDescription>Frontend readiness overview</CardDescription>
              </div>
            </CardHeader>
            <CardContent className="space-y-3">
              <div className="flex items-center justify-between p-2.5 bg-slate-950/50 rounded-lg border border-slate-800/60 text-xs">
                <div className="flex items-center gap-2">
                  <Shield className="w-4 h-4 text-emerald-400" />
                  <span className="font-semibold text-slate-200">Authentication & JWT</span>
                </div>
                <Badge variant="emerald" size="sm">Active</Badge>
              </div>

              <div className="flex items-center justify-between p-2.5 bg-slate-950/50 rounded-lg border border-slate-800/60 text-xs">
                <div className="flex items-center gap-2">
                  <Utensils className="w-4 h-4 text-slate-400" />
                  <span className="text-slate-300">Customer Public Menu</span>
                </div>
                <Badge variant="emerald" size="sm">Active</Badge>
              </div>

              <div className="flex items-center justify-between p-2.5 bg-slate-950/50 rounded-lg border border-slate-800/60 text-xs">
                <div className="flex items-center gap-2">
                  <ChefHat className="w-4 h-4 text-slate-500" />
                  <span className="text-slate-400">Kitchen Display</span>
                </div>
                <Badge variant="slate" size="sm">Soon</Badge>
              </div>

              <div className="flex items-center justify-between p-2.5 bg-slate-950/50 rounded-lg border border-slate-800/60 text-xs">
                <div className="flex items-center gap-2">
                  <Users className="w-4 h-4 text-slate-500" />
                  <span className="text-slate-400">Employee Management</span>
                </div>
                <Badge variant="slate" size="sm">Soon</Badge>
              </div>

              <div className="flex items-center justify-between p-2.5 bg-slate-950/50 rounded-lg border border-slate-800/60 text-xs">
                <div className="flex items-center gap-2">
                  <BarChart3 className="w-4 h-4 text-slate-500" />
                  <span className="text-slate-400">Analytics & Reports</span>
                </div>
                <Badge variant="slate" size="sm">Soon</Badge>
              </div>
            </CardContent>
          </Card>
        </div>
      </div>
    </AppShell>
  );
};
