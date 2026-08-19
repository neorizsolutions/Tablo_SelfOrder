const BASE_URL = 'http://localhost:5130/api/v1';

export interface ApiResponse<T> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}

export async function apiFetch<T>(
  path: string,
  options?: RequestInit
): Promise<ApiResponse<T>> {
  try {
    const res = await fetch(`${BASE_URL}${path}`, {
      headers: { 'Content-Type': 'application/json' },
      ...options,
    });
    const data: ApiResponse<T> = await res.json();
    return data;
  } catch (err) {
    return {
      succeeded: false,
      message: err instanceof Error ? err.message : 'Network error',
    };
  }
}

// ── Health ──────────────────────────────────────────────────────────────────

export async function fetchHealth(): Promise<ApiResponse<string>> {
  return apiFetch('/health');
}

export async function fetchDbHealth(): Promise<ApiResponse<string>> {
  return apiFetch('/health/db');
}

export async function fetchMockError(): Promise<ApiResponse<never>> {
  return apiFetch('/health/error');
}

// ── Public Customer Ordering ─────────────────────────────────────────────────

export interface PublicMenuItemResponse {
  id: string;
  name: string;
  description: string | null;
  price: number;
  image: string | null;
  isAvailable: boolean;
  displayOrder: number;
}

export interface PublicMenuCategoryResponse {
  id: string;
  name: string;
  description: string | null;
  displayOrder: number;
  items: PublicMenuItemResponse[];
}

export interface PublicMenuResponse {
  restaurantName: string;
  restaurantLogo: string | null;
  tableNumber: string;
  currency: string;
  isOrderingEnabled: boolean;
  categories: PublicMenuCategoryResponse[];
}

export interface PublicOrderItemResponse {
  itemName: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
}

export interface PublicOrderResponse {
  orderNumber: string;
  restaurantName: string;
  tableNumber: string;
  status: string;
  subtotal: number;
  discount: number;
  tax: number;
  serviceCharge: number;
  total: number;
  items: PublicOrderItemResponse[];
  createdAtUtc: string;
  publicOrderToken: string;
}

export async function fetchPublicMenu(qrToken: string): Promise<ApiResponse<PublicMenuResponse>> {
  return apiFetch(`/public/menu/${encodeURIComponent(qrToken)}`);
}

export interface CreateOrderItemPayload {
  menuItemId: string;
  quantity: number;
}

export async function createPublicOrder(
  qrToken: string,
  items: CreateOrderItemPayload[]
): Promise<ApiResponse<PublicOrderResponse>> {
  return apiFetch('/public/orders', {
    method: 'POST',
    body: JSON.stringify({ qrToken, items }),
  });
}

export async function fetchPublicOrder(publicOrderToken: string): Promise<ApiResponse<PublicOrderResponse>> {
  return apiFetch(`/public/orders/${encodeURIComponent(publicOrderToken)}`);
}
