export type UserRole = 'RestaurantOwner' | 'Manager' | 'Kitchen' | 'Waiter' | 'Admin' | string;

export interface UserDto {
  id: string;
  username: string;
  email: string;
  role: UserRole;
}

export interface TenantDto {
  id: string;
  name: string;
  enabledModules?: string[];
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  refreshToken: string;
  expiresAt: string;
  user: UserDto;
  tenant: TenantDto | null;
  permissions: string[];
}

export interface MeResponse {
  userId: string;
  name: string;
  email: string;
  restaurantId: string | null;
  restaurantName: string | null;
  role: UserRole;
  permissions: string[];
  enabledModules?: string[];
}

export interface RefreshTokenRequest {
  accessToken: string;
  refreshToken: string;
}

export interface AuthTokens {
  accessToken: string;
  refreshToken: string;
}
