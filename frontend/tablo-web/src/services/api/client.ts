import { ENV } from '../../app/config/env';
import { authStorage } from '../storage/authStorage';
import type { ApiResponse } from '../../types/api';
import type { LoginResponse } from '../../types/auth';

interface RequestOptions extends RequestInit {
  skipAuth?: boolean;
}

let isRefreshing = false;
let failedQueue: Array<{
  resolve: (value: ApiResponse<any>) => void;
  reject: (reason?: any) => void;
  endpoint: string;
  options?: RequestOptions;
}> = [];

const processQueue = (error: boolean, newAccessToken?: string) => {
  failedQueue.forEach(prom => {
    if (error) {
      prom.resolve({
        succeeded: false,
        message: 'Session expired. Please log in again.',
      });
    } else if (newAccessToken) {
      // Retry with new token
      apiClient<any>(prom.endpoint, prom.options).then(prom.resolve).catch(prom.reject);
    }
  });

  failedQueue = [];
};

export async function apiClient<T>(
  endpoint: string,
  options: RequestOptions = {}
): Promise<ApiResponse<T>> {
  const { skipAuth = false, headers: customHeaders, ...restOptions } = options;

  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    ...(customHeaders as Record<string, string>),
  };

  if (!skipAuth) {
    const token = authStorage.getAccessToken();
    if (token) {
      headers['Authorization'] = `Bearer ${token}`;
    }
  }

  const url = endpoint.startsWith('http') ? endpoint : `${ENV.API_BASE_URL}${endpoint}`;

  try {
    const response = await fetch(url, {
      ...restOptions,
      headers,
    });

    // Handle 401 Unauthorized by attempting token refresh (if auth was supplied and not already refreshing auth/refresh endpoint)
    if (response.status === 401 && !skipAuth && !endpoint.includes('/auth/refresh') && !endpoint.includes('/auth/login')) {
      const tokens = authStorage.getTokens();

      if (!tokens) {
        authStorage.clearTokens();
        return {
          succeeded: false,
          message: 'Unauthorized. Please log in.',
        };
      }

      if (isRefreshing) {
        return new Promise<ApiResponse<T>>((resolve, reject) => {
          failedQueue.push({ resolve, reject, endpoint, options });
        });
      }

      isRefreshing = true;

      try {
        const refreshRes = await fetch(`${ENV.API_BASE_URL}/auth/refresh`, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            accessToken: tokens.accessToken,
            refreshToken: tokens.refreshToken,
          }),
        });

        if (refreshRes.ok) {
          const refreshData: ApiResponse<LoginResponse> = await refreshRes.json();
          if (refreshData.succeeded && refreshData.data) {
            authStorage.setTokens({
              accessToken: refreshData.data.accessToken,
              refreshToken: refreshData.data.refreshToken,
            });

            isRefreshing = false;
            processQueue(false, refreshData.data.accessToken);

            // Retry original request with new token
            headers['Authorization'] = `Bearer ${refreshData.data.accessToken}`;
            const retryRes = await fetch(url, { ...restOptions, headers });
            return await retryRes.json();
          }
        }
      } catch {
        // Refresh failed
      }

      isRefreshing = false;
      authStorage.clearTokens();
      processQueue(true);
      return {
        succeeded: false,
        message: 'Session expired. Please log in again.',
      };
    }

    const data: ApiResponse<T> = await response.json();
    return data;
  } catch (err) {
    return {
      succeeded: false,
      message: err instanceof Error ? err.message : 'Network error occurred. Please check your connection.',
    };
  }
}
