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
    ...(customHeaders as Record<string, string>),
  };

  if (!(restOptions.body instanceof FormData) && !headers['Content-Type']) {
    headers['Content-Type'] = 'application/json';
  }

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
    let data: any;
    const text = await response.text();
    if (text) {
      try {
        data = JSON.parse(text);
      } catch (e) {
        data = {
          succeeded: false,
          message: `Server returned non-JSON response (Status ${response.status})`,
        };
      }
    } else {
      data = response.ok ? {} : {
        succeeded: false,
        message: `Request failed with status ${response.status}`,
      };
    }

    if (!response.ok && !data.message && !data.errors) {
       data.succeeded = data.Succeeded ?? false;
       data.message = data.Message || `HTTP Error ${response.status}: ${response.statusText}`;
       if (data.Errors) data.errors = data.Errors;
    }

    if (!response.ok) {
       const correlationId = response.headers.get('x-correlation-id') || data.correlationId || data.CorrelationId;
       if (correlationId) {
         console.error(`API Error [${response.status}] at ${url}. Correlation ID: ${correlationId}`);
       } else {
         console.error(`API Error [${response.status}] at ${url}.`);
       }
    }

    if (response.status === 403 && (data.message === "Your account access has been blocked by the platform administrator." || data.Message === "Your account access has been blocked by the platform administrator.")) {
      window.dispatchEvent(new CustomEvent('account-blocked'));
    }

    // Map PascalCase to camelCase if they exist
    if (data.Succeeded !== undefined) data.succeeded = data.Succeeded;
    if (data.Message !== undefined) data.message = data.Message;
    if (data.Data !== undefined) data.data = data.Data;
    if (data.Errors !== undefined) data.errors = data.Errors;

    return data as ApiResponse<T>;
  } catch (err) {
    return {
      succeeded: false,
      message: err instanceof Error ? err.message : 'Network error occurred. Please check your connection.',
    };
  }
}
