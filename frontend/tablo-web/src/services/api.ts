import { apiClient } from './api/client';
import { ENV } from '../app/config/env';

export interface ApiResponse<T> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}

// ── Health ──────────────────────────────────────────────────────────────────

export async function fetchHealth(): Promise<ApiResponse<string>> {
  return apiClient<string>('/health', { skipAuth: true });
}

export async function fetchDbHealth(): Promise<ApiResponse<string>> {
  return apiClient<string>('/health/db', { skipAuth: true });
}


// ── Public Customer Ordering ─────────────────────────────────────────────────

export interface PublicMenuItemResponse {
  id: string;
  name: string;
  description: string | null;
  price: number;
  image: string | null;
  isAvailable: boolean;
  availableStock?: number;
  displayOrder: number;
  stockTrackingEnabled: boolean;
  stockQuantity: number | null;
  lowStockThreshold: number | null;
  modifiers?: { id: string; name: string; price: number }[];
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
  customerName?: string;
  customerPhone?: string;
  /** Internal order ID (Guid) — needed for payment intent creation. */
  orderId?: string;
  reservationExpiresAtUtc?: string;
}

export async function fetchPublicMenu(qrToken: string): Promise<ApiResponse<PublicMenuResponse>> {
  return apiClient<PublicMenuResponse>(`/public/menu/${encodeURIComponent(qrToken)}`, { skipAuth: true });
}

export interface CreateOrderItemPayload {
  menuItemId: string;
  quantity: number;
  modifierIds?: string[];
}

export async function createPublicOrder(
  qrToken: string,
  items: CreateOrderItemPayload[],
  customerName?: string,
  customerPhone?: string,
  idempotencyToken?: string
): Promise<ApiResponse<PublicOrderResponse>> {
  return apiClient<PublicOrderResponse>('/public/orders', {
    method: 'POST',
    body: JSON.stringify({ qrToken, items, customerName, customerPhone, idempotencyToken }),
    skipAuth: true,
  });
}

export async function fetchPublicOrder(publicOrderToken: string): Promise<ApiResponse<PublicOrderResponse>> {
  return apiClient<PublicOrderResponse>(`/public/orders/${encodeURIComponent(publicOrderToken)}`, { skipAuth: true });
}

// ── Payments ─────────────────────────────────────────────────────────────────

export interface PaymentIntentResponse {
  orderId: string;
  transactionId: string;
  razorpayOrderId: string;   // Same as transactionId for Razorpay — the Razorpay Order ID
  amount: number;
  currency: string;
  gateway: string;
  status: string;
  publicKey?: string;        // Razorpay Key ID (publishable) — safe for browser
  clientSecret?: string;     // Stripe client secret (not used for Razorpay)
}

export interface VerifyPaymentResponse {
  orderId: string;
  orderNumber: string;
  publicOrderToken: string;
  amount: number;
  currency: string;
  gatewayPaymentId: string;  // razorpay_payment_id — safe to store/display
  isVerified: boolean;
  restaurantName?: string;
}

/**
 * Creates a Razorpay order on the backend.
 * Returns the Razorpay Order ID and Key ID (publishable) for the browser checkout.
 * NEVER returns the API secret.
 */
export async function createPaymentIntent(
  orderId: string,
  gateway: string
): Promise<ApiResponse<PaymentIntentResponse>> {
  return apiClient<PaymentIntentResponse>('/public/payments/intent', {
    method: 'POST',
    body: JSON.stringify({ orderId, gateway }),
    skipAuth: true,
  });
}

/**
 * Server-side verifies the Razorpay payment after checkout completes.
 * The backend cryptographically verifies the signature before marking the order as Paid.
 * This is the authoritative confirmation of payment — never trust the frontend alone.
 */
export async function verifyPayment(
  orderId: string,
  razorpayOrderId: string,
  razorpayPaymentId: string,
  razorpaySignature: string
): Promise<ApiResponse<VerifyPaymentResponse>> {
  return apiClient<VerifyPaymentResponse>('/public/payments/verify', {
    method: 'POST',
    body: JSON.stringify({ orderId, razorpayOrderId, razorpayPaymentId, razorpaySignature }),
    skipAuth: true,
  });
}

/** Returns the receipt PDF endpoint URL for the customer to download. */
export function getReceiptUrl(publicOrderToken: string): string {
  return `${ENV.API_BASE_URL}/public/orders/${encodeURIComponent(publicOrderToken)}/receipt`;
}

// ── Platform Admin ──────────────────────────────────────────────────────────

export interface PlatformRestaurantResponse {
  id: string;
  name: string;
  address: string | null;
  phone: string | null;
  logo: string | null;
  isActive: boolean;
  ownerUsername: string;
  ownerEmail: string;
  createdAtUtc: string;
  hasPaymentConfigured: boolean;
  menuItemsCount: number;
  ordersCount: number;
}

export async function fetchPlatformRestaurants(): Promise<ApiResponse<PlatformRestaurantResponse[]>> {
  return apiClient('/platformadmin/restaurants');
}

export async function fetchPlatformRestaurant(id: string): Promise<ApiResponse<PlatformRestaurantResponse>> {
  return apiClient(`/platformadmin/restaurants/${id}`);
}

export async function createPlatformRestaurant(payload: any): Promise<ApiResponse<PlatformRestaurantResponse>> {
  return apiClient('/platformadmin/restaurants', {
    method: 'POST',
    body: JSON.stringify(payload),
  });
}

export async function updatePlatformRestaurant(id: string, payload: any): Promise<ApiResponse<PlatformRestaurantResponse>> {
  return apiClient(`/platformadmin/restaurants/${id}`, {
    method: 'PUT',
    body: JSON.stringify(payload),
  });
}

export interface PlatformDashboardRestaurantDto {
  id: string;
  name: string;
  ownerUsername: string;
  createdUtc: string;
  isActive: boolean;
}

export interface PlatformDashboardOrderDto {
  id: string;
  orderNumber: string;
  restaurantName: string;
  total: number;
  status: string;
  paymentStatus: string;
  createdUtc: string;
}

export interface PlatformDashboardSummary {
  totalRestaurants: number;
  activeRestaurants: number;
  disabledRestaurants: number;
  todayOrdersCount: number;
  todayPaidOrdersCount: number;
  todayRevenue: number;
  totalOrdersCount: number;
  totalRevenue: number;
  recentRestaurants: PlatformDashboardRestaurantDto[];
  recentOrders: PlatformDashboardOrderDto[];
}

export async function fetchPlatformDashboardSummary(): Promise<ApiResponse<PlatformDashboardSummary>> {
  return apiClient('/platformadmin/dashboard');
}

export interface PlatformOrderItemResponse {
  id: string;
  menuItemId: string;
  itemName: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
}

export interface PlatformOrderResponse {
  id: string;
  orderNumber: string;
  status: string;
  subtotal: number;
  discount: number;
  tax: number;
  serviceCharge: number;
  total: number;
  restaurantId: string;
  restaurantName: string;
  restaurantTableId: string | null;
  channel: string;
  fulfillmentType: string;
  paymentStatus: string;
  items: PlatformOrderItemResponse[];
  createdUtc: string;
  publicOrderToken: string;
  customerName: string | null;
  customerPhone: string | null;
  billProcessed: boolean;
  billProcessedAtUtc: string | null;
}

export async function fetchPlatformOrders(): Promise<ApiResponse<PlatformOrderResponse[]>> {
  return apiClient('/platformadmin/orders');
}
