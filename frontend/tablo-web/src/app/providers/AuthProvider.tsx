import React, { createContext, useState, useEffect, useCallback } from 'react';
import { authApi } from '../../services/api/authApi';
import { authStorage } from '../../services/storage/authStorage';
import type { LoginRequest, MeResponse, TenantDto } from '../../types/auth';

export interface AuthContextType {
  user: MeResponse | null;
  tenant: TenantDto | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  error: string | null;
  login: (credentials: LoginRequest) => Promise<boolean>;
  registerOwner: (data: any) => Promise<boolean>;
  logout: () => Promise<void>;
  clearError: () => void;
  refreshUser: () => Promise<void>;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<MeResponse | null>(null);
  const [tenant, setTenant] = useState<TenantDto | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);
  const [error, setError] = useState<string | null>(null);

  const initAuth = useCallback(async () => {
    const tokens = authStorage.getTokens();
    if (!tokens) {
      setIsLoading(false);
      return;
    }

    try {
      const res = await authApi.getCurrentUser();
      if (res.succeeded && res.data) {
        setUser(res.data);
        if (res.data.restaurantId && res.data.restaurantName) {
          setTenant({
            id: res.data.restaurantId,
            name: res.data.restaurantName,
            enabledModules: res.data.enabledModules,
          });
        }
      } else {
        authStorage.clearTokens();
      }
    } catch {
      authStorage.clearTokens();
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    initAuth();
  }, [initAuth]);

  const login = async (credentials: LoginRequest): Promise<boolean> => {
    setError(null);
    setIsLoading(true);

    try {
      const res = await authApi.login(credentials);
      if (res.succeeded && res.data) {
        authStorage.setTokens({
          accessToken: res.data.accessToken,
          refreshToken: res.data.refreshToken,
        });

        if (res.data.tenant) {
          setTenant(res.data.tenant);
        }

        // Fetch detailed user details via /auth/me
        const meRes = await authApi.getCurrentUser();
        if (meRes.succeeded && meRes.data) {
          setUser(meRes.data);
          if (meRes.data.restaurantId && meRes.data.restaurantName) {
            setTenant({
              id: meRes.data.restaurantId,
              name: meRes.data.restaurantName,
              enabledModules: meRes.data.enabledModules,
            });
          }
        } else if (res.data.user) {
          // Fallback if /me takes extra time
          setUser({
            userId: res.data.user.id,
            name: res.data.user.username,
            email: res.data.user.email,
            role: res.data.user.role,
            restaurantId: res.data.tenant?.id ?? null,
            restaurantName: res.data.tenant?.name ?? null,
            permissions: res.data.permissions ?? [],
          });
        }

        setIsLoading(false);
        return true;
      } else {
        setError(res.message || 'Invalid email or password.');
        setIsLoading(false);
        return false;
      }
    } catch (err) { console.error(err);
      setError(err instanceof Error ? err.message : 'An unexpected error occurred.');
      setIsLoading(false);
      return false;
    }
  };

  const registerOwner = async (data: any): Promise<boolean> => {
    setError(null);
    setIsLoading(true);

    try {
      const res = await authApi.registerOwner(data);
      if (res.succeeded && res.data) {
        authStorage.setTokens({
          accessToken: res.data.accessToken,
          refreshToken: res.data.refreshToken,
        });

        if (res.data.tenant) {
          setTenant(res.data.tenant);
        }

        // Fetch detailed user details via /auth/me
        const meRes = await authApi.getCurrentUser();
        if (meRes.succeeded && meRes.data) {
          setUser(meRes.data);
          if (meRes.data.restaurantId && meRes.data.restaurantName) {
            setTenant({
              id: meRes.data.restaurantId,
              name: meRes.data.restaurantName,
              enabledModules: meRes.data.enabledModules,
            });
          }
        } else if (res.data.user) {
          setUser({
            userId: res.data.user.id,
            name: res.data.user.username,
            email: res.data.user.email,
            role: res.data.user.role,
            restaurantId: res.data.tenant?.id ?? null,
            restaurantName: res.data.tenant?.name ?? null,
            permissions: res.data.permissions ?? [],
          });
        }

        setIsLoading(false);
        return true;
      } else {
        setError(res.message || 'Registration failed.');
        setIsLoading(false);
        return false;
      }
    } catch (err) { console.error(err);
      setError(err instanceof Error ? err.message : 'An unexpected error occurred.');
      setIsLoading(false);
      return false;
    }
  };

  const logout = async () => {
    const refreshToken = authStorage.getRefreshToken();
    if (refreshToken) {
      try {
        await authApi.revokeToken(refreshToken);
      } catch {
        // Ignore best-effort revocation error
      }
    }

    authStorage.clearTokens();
    setUser(null);
    setTenant(null);
  };

  const clearError = () => setError(null);

  const refreshUser = useCallback(async () => {
    if (!authStorage.getAccessToken()) return;
    try {
      const res = await authApi.getCurrentUser();
      if (res.succeeded && res.data) {
        setUser(res.data);
        if (res.data.restaurantId && res.data.restaurantName) {
          setTenant({
            id: res.data.restaurantId,
            name: res.data.restaurantName,
            enabledModules: res.data.enabledModules,
          });
        }
      }
    } catch {
      // Best-effort session sync
    }
  }, []);

  // Propagate module and entitlement changes to active sessions automatically
  useEffect(() => {
    if (!user) return;
    const interval = setInterval(() => {
      refreshUser();
    }, 60000);

    const onFocus = () => {
      refreshUser();
    };
    window.addEventListener('focus', onFocus);

    return () => {
      clearInterval(interval);
      window.removeEventListener('focus', onFocus);
    };
  }, [user, refreshUser]);

  return (
    <AuthContext.Provider
      value={{
        user,
        tenant,
        isAuthenticated: !!user,
        isLoading,
        error,
        login,
        registerOwner,
        logout,
        clearError,
        refreshUser,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};
