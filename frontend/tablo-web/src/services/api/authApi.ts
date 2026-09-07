import { apiClient } from './client';
import type { ApiResponse } from '../../types/api';
import type { LoginRequest, LoginResponse, MeResponse, RefreshTokenRequest } from '../../types/auth';

export const authApi = {
  async login(credentials: LoginRequest): Promise<ApiResponse<LoginResponse>> {
    return apiClient<LoginResponse>('/auth/login', {
      method: 'POST',
      body: JSON.stringify(credentials),
      skipAuth: true,
    });
  },

  async getCurrentUser(): Promise<ApiResponse<MeResponse>> {
    return apiClient<MeResponse>('/auth/me');
  },

  async refreshToken(payload: RefreshTokenRequest): Promise<ApiResponse<LoginResponse>> {
    return apiClient<LoginResponse>('/auth/refresh', {
      method: 'POST',
      body: JSON.stringify(payload),
      skipAuth: true,
    });
  },

  async registerOwner(data: any): Promise<ApiResponse<LoginResponse>> {
    return apiClient<LoginResponse>('/auth/register-owner', {
      method: 'POST',
      body: JSON.stringify(data),
      skipAuth: true,
    });
  },

  async revokeToken(refreshToken: string): Promise<ApiResponse<string>> {
    return apiClient<string>('/auth/revoke', {
      method: 'POST',
      body: JSON.stringify({ refreshToken }),
    });
  },
};
