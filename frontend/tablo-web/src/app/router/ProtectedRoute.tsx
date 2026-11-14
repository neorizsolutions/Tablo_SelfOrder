import React from 'react';
import { Navigate, useLocation, Outlet } from 'react-router-dom';
import { useAuth } from '../../features/auth/hooks/useAuth';
import { LoadingState } from '../../components/feedback/LoadingState';

export interface ProtectedRouteProps {
  requiredRole?: string;
  requiredModule?: string;
  requiredPermission?: string;
  children?: React.ReactNode;
}

export const ProtectedRoute: React.FC<ProtectedRouteProps> = ({ requiredRole, requiredModule, requiredPermission, children }) => {
  const { user, tenant, isAuthenticated, isLoading } = useAuth();
  const location = useLocation();

  if (isLoading) {
    return <LoadingState fullScreen message="Restoring session..." />;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (requiredRole && user?.role !== requiredRole) {
    return <Navigate to="/dashboard" replace />;
  }

  // Employee permission check (e.g., order.create for Counter Billing)
  if (requiredPermission && user?.role !== 'PlatformAdmin') {
    if (!user?.permissions || !user.permissions.includes(requiredPermission)) {
      return <Navigate to="/dashboard" replace />;
    }
  }

  if (requiredModule && user?.role !== 'PlatformAdmin') {
    const enabledModules = user?.enabledModules ?? tenant?.enabledModules;
    if (enabledModules) {
      if (!enabledModules.includes(requiredModule)) {
        return <Navigate to="/dashboard" replace />;
      }
      if (requiredModule === 'CollectionScanner' && !enabledModules.includes('OnlineOrdering')) {
        return <Navigate to="/dashboard" replace />;
      }
    }
  }

  return children ? <>{children}</> : <Outlet />;
};
