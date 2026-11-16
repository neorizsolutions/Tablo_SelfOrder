import { apiClient } from './api/client';
import { ENV } from '../app/config/env';

export interface ApiResponse<T> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}

// ── Shared Enums ────────────────────────────────────────────────────────────

export const AccessStatus = {
  Active: 0,
  Blocked: 1,
} as const;
export type AccessStatus = typeof AccessStatus[keyof typeof AccessStatus];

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
  theme?: { primaryColor: string; accentColor: string };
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
  idempotencyToken?: string,
  fulfillmentType?: 0 | 1
): Promise<ApiResponse<PublicOrderResponse>> {
  return apiClient<PublicOrderResponse>('/public/orders', {
    method: 'POST',
    body: JSON.stringify({ qrToken, items, customerName, customerPhone, idempotencyToken, fulfillmentType }),
    skipAuth: true,
  });
}

export async function fetchPublicOrder(publicOrderToken: string): Promise<ApiResponse<PublicOrderResponse>> {
  return apiClient<PublicOrderResponse>(`/public/orders/${encodeURIComponent(publicOrderToken)}`, { skipAuth: true });
}

export async function releasePublicReservation(publicOrderToken: string): Promise<ApiResponse<void>> {
  return apiClient<void>(`/public/orders/${encodeURIComponent(publicOrderToken)}/release-reservation`, {
    method: 'POST',
    skipAuth: true,
  });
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
  enabledModules: string[];
  id: string;
  name: string;
  address: string | null;
  phone: string | null;
  logo: string | null;
  isActive: boolean;
  ownerUsername: string;
  ownerEmail: string;
  ownerIsActive: boolean;
  createdAtUtc: string;
  hasPaymentConfigured: boolean;
  menuItemsCount: number;
  ordersCount: number;
  accessStatus: AccessStatus;
  planName?: string | null;
  subscriptionStartUtc?: string | null;
  subscriptionEndUtc?: string | null;
  hasQrCode: boolean;
  customMenuThemeEnabled: boolean;
  annualSubscriptionAmount?: number | null;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export async function fetchPlatformRestaurants(
  page: number = 1,
  pageSize: number = 20,
  search?: string,
  isActive?: boolean,
  sortBy?: string,
  sortDirection?: string,
  accessStatus?: AccessStatus,
  expiryStatus?: string
): Promise<ApiResponse<PagedResponse<PlatformRestaurantResponse>>> {
  const params = new URLSearchParams();
  params.append('page', page.toString());
  params.append('pageSize', pageSize.toString());
  if (search) params.append('search', search);
  if (isActive !== undefined) params.append('isActive', isActive.toString());
  if (sortBy) params.append('sortBy', sortBy);
  if (sortDirection) params.append('sortDirection', sortDirection);
  if (accessStatus !== undefined) params.append('accessStatus', accessStatus.toString());
  if (expiryStatus && expiryStatus !== 'ALL') params.append('expiryStatus', expiryStatus);

  return apiClient(`/platformadmin/restaurants?${params.toString()}`);
}

export async function fetchPlatformRestaurant(id: string): Promise<ApiResponse<PlatformRestaurantResponse>> {
  return apiClient(`/platformadmin/restaurants/${id}`);
}

export async function fetchPlatformRestaurantById(id: string): Promise<ApiResponse<PlatformRestaurantResponse>> {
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

export async function updateRestaurantRenewalDate(id: string, renewalDate: string): Promise<ApiResponse<boolean>> {
  return apiClient(`/platformadmin/restaurants/${id}/renewal-date`, {
    method: 'PUT',
    body: JSON.stringify({ renewalDate }),
  });
}

export async function updateOwnerStatus(restaurantId: string, isActive: boolean): Promise<ApiResponse<boolean>> {
  return apiClient(`/platformadmin/restaurants/${restaurantId}/owner/status`, {
    method: 'PUT',
    body: JSON.stringify({ isActive }),
  });
}

export async function deletePlatformRestaurant(id: string): Promise<ApiResponse<boolean>> {
  return apiClient<boolean>('/platformadmin/restaurants/' + encodeURIComponent(id), { method: 'DELETE' });
}

export async function blockRestaurantAccess(restaurantId: string, reason?: string): Promise<ApiResponse<boolean>> {
  return apiClient(`/platformadmin/restaurants/${restaurantId}/access/block`, {
    method: 'PUT',
    body: JSON.stringify({ reason }),
  });
}

export async function restoreRestaurantAccess(restaurantId: string, reason?: string): Promise<ApiResponse<boolean>> {
  return apiClient(`/platformadmin/restaurants/${restaurantId}/access/restore`, {
    method: 'PUT',
    body: JSON.stringify({ reason }),
  });
}

export interface PlatformDashboardRestaurantDto {
  id: string;
  name: string;
  ownerUsername: string;
  createdAtUtc: string;
  isActive: boolean;
  accessStatus: AccessStatus;
  planName?: string | null;
  subscriptionStartUtc?: string | null;
  subscriptionEndUtc?: string | null;
}

export interface PlatformDashboardOrderDto {
  id: string;
  orderNumber: string;
  restaurantName: string;
  total: number;
  status: string;
  paymentStatus: string;
  createdAtUtc: string;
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
  blockedRestaurants?: number;
  expiringSoonSubscriptions?: number;
  expiredSubscriptions?: number;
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
  createdAtUtc: string;
  publicOrderToken: string;
  customerName: string | null;
  customerPhone: string | null;
  billProcessed: boolean;
  billProcessedAtUtc: string | null;
}

export async function fetchPlatformOrders(
  page: number = 1,
  pageSize: number = 20,
  search?: string,
  status?: string,
  paymentStatus?: string,
  sortBy?: string,
  sortDirection?: string
): Promise<ApiResponse<PagedResponse<PlatformOrderResponse>>> {
  const params = new URLSearchParams();
  params.append('page', page.toString());
  params.append('pageSize', pageSize.toString());
  if (search) params.append('search', search);
  if (status) params.append('status', status);
  if (paymentStatus) params.append('paymentStatus', paymentStatus);
  if (sortBy) params.append('sortBy', sortBy);
  if (sortDirection) params.append('sortDirection', sortDirection);

  return apiClient(`/platformadmin/orders?${params.toString()}`);
}

// ── Audit Logs ──────────────────────────────────────────────────────────────

export interface AuditLogResponse {
  id: string;
  actorUserId: string;
  actorRole: string;
  action: number;
  actionName: string;
  restaurantId?: string;
  restaurantName?: string;
  timestampUtc: string;
  reason?: string;
  details?: string;
  correlationId?: string;
}

export async function fetchAuditLogs(
  page: number = 1,
  pageSize: number = 20,
  restaurantId?: string,
  action?: number,
  startDate?: string,
  endDate?: string,
  correlationId?: string

): Promise<ApiResponse<PagedResponse<AuditLogResponse>>> {
  const params = new URLSearchParams();
  params.append('page', page.toString());
  params.append('pageSize', pageSize.toString());
  if (restaurantId) params.append('restaurantId', restaurantId);
  if (action) params.append('action', action.toString());
  if (startDate) params.append('startDate', startDate);
  if (endDate) params.append('endDate', endDate);
  if (correlationId) params.append('correlationId', correlationId);

  return apiClient<PagedResponse<AuditLogResponse>>(`/platformadmin/audit-logs?${params.toString()}`);
}

export interface ExceptionDetail {
  exceptionType: string;
  message: string;
  stackTrace: string;
  innerException?: ExceptionDetail;
}

export interface ExceptionLogResponse {
  timestampUtc: string;
  level: string;
  correlationId?: string;
  httpMethod?: string;
  requestPath?: string;
  statusCode?: number;
  userId?: string;
  role?: string;
  restaurantId?: string;
  exceptionType?: string;
  message: string;
  traceId?: string;
  environment?: string;
  exceptionDetail?: ExceptionDetail;
}

export async function fetchExceptionLogs(
  page: number = 1,
  pageSize: number = 20,
  correlationId?: string
): Promise<ApiResponse<PagedResponse<ExceptionLogResponse>>> {
  const params = new URLSearchParams();
  params.append('page', page.toString());
  params.append('pageSize', pageSize.toString());
  if (correlationId) params.append('correlationId', correlationId);

  return apiClient<PagedResponse<ExceptionLogResponse>>(`/platformadmin/exception-logs?${params.toString()}`);
}

// -- Public Digital Menu ------------------------------------------------------

export interface PublicDigitalMenuItemResponse {
  id: string;
  name: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isAvailable: boolean;
  displayOrder: number;
}

export interface PublicDigitalMenuCategoryResponse {
  id: string;
  name: string;
  description: string | null;
  displayOrder: number;
  items: PublicDigitalMenuItemResponse[];
}

export interface PublicDigitalMenuResponse {
  theme?: { primaryColor: string; accentColor: string };
  restaurantId: string;
  restaurantName: string;
  address: string | null;
  phone: string | null;
  logoUrl: string | null;
  currency: string;
  categories: PublicDigitalMenuCategoryResponse[];
}

export async function fetchPublicDigitalMenu(qrToken: string): Promise<ApiResponse<PublicDigitalMenuResponse>> {
  return apiClient<PublicDigitalMenuResponse>(`/public/digital-menu/${encodeURIComponent(qrToken)}`, {
    skipAuth: true,
  });
}

// ── Subscription Plans & Modules ──────────────────────────────────────────

export type ModuleOverrideState = 0 | 1 | 2; // 0: Default, 1: Enabled, 2: Disabled

export interface SubscriptionPlan {
  id: string;
  name: string;
  slug: string;
  description?: string;
  annualPrice?: number | null;
  currency: string;
  isActive: boolean;
  isPublic: boolean;
  isRecommended: boolean;
  displayOrder: number;
  includedModules: string[];
  assignedRestaurantsCount: number;
  createdAtUtc: string;
}

export interface CreateSubscriptionPlanRequest {
  name: string;
  description?: string;
  annualPrice?: number | null;
  currency?: string;
  isActive: boolean;
  isPublic: boolean;
  isRecommended: boolean;
  displayOrder: number;
  includedModules: string[];
}

export interface UpdateSubscriptionPlanRequest {
  name: string;
  description?: string;
  annualPrice?: number | null;
  currency?: string;
  isActive: boolean;
  isPublic: boolean;
  isRecommended: boolean;
  displayOrder: number;
  includedModules: string[];
}

export interface RestaurantModuleOverrideDto {
  moduleKey: string;
  moduleName: string;
  overrideState: ModuleOverrideState;
  planDefault: boolean;
  effectiveEnabled: boolean;
  effectiveReason?: string;
}

export interface RestaurantSubscriptionDetails {
  planId?: string | null;
  planName?: string | null;
  startUtc?: string | null;
  endUtc?: string | null;
  status: string;
  modules: RestaurantModuleOverrideDto[];
  effectiveModules: string[];
}

export interface AssignRestaurantPlanRequest {
  planId?: string | null;
  subscriptionStartUtc?: string | null;
  subscriptionEndUtc?: string | null;
  moduleOverrides?: Record<string, ModuleOverrideState>;
}

export interface PlanImpactSummary {
  planId: string;
  planName: string;
  assignedRestaurantsCount: number;
  affectedRestaurants: {
    restaurantId: string;
    restaurantName: string;
    currentModules: string[];
    proposedModules: string[];
    hasChanges: boolean;
  }[];
}

export interface PublicPlan {
  id: string;
  name: string;
  slug: string;
  description?: string;
  annualPrice?: number | null;
  currency: string;
  isRecommended: boolean;
  displayOrder: number;
  includedModules: string[];
}

export async function fetchPlatformPlans(): Promise<ApiResponse<SubscriptionPlan[]>> {
  return apiClient<SubscriptionPlan[]>('/platformadmin/plans');
}

export async function fetchPlatformPlanById(id: string): Promise<ApiResponse<SubscriptionPlan>> {
  return apiClient<SubscriptionPlan>(`/platformadmin/plans/${id}`);
}

export async function createPlatformPlan(data: CreateSubscriptionPlanRequest): Promise<ApiResponse<SubscriptionPlan>> {
  return apiClient<SubscriptionPlan>('/platformadmin/plans', {
    method: 'POST',
    body: JSON.stringify(data),
  });
}

export async function updatePlatformPlan(id: string, data: UpdateSubscriptionPlanRequest): Promise<ApiResponse<SubscriptionPlan>> {
  return apiClient<SubscriptionPlan>(`/platformadmin/plans/${id}`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

export async function togglePlatformPlanStatus(id: string, isActive: boolean): Promise<ApiResponse<boolean>> {
  return apiClient<boolean>(`/platformadmin/plans/${id}/status`, {
    method: 'PUT',
    body: JSON.stringify(isActive),
  });
}

export async function fetchRestaurantSubscription(id: string): Promise<ApiResponse<RestaurantSubscriptionDetails>> {
  return apiClient<RestaurantSubscriptionDetails>(`/platformadmin/restaurants/${id}/subscription`);
}

export async function assignRestaurantPlan(id: string, data: AssignRestaurantPlanRequest): Promise<ApiResponse<RestaurantSubscriptionDetails>> {
  return apiClient<RestaurantSubscriptionDetails>(`/platformadmin/restaurants/${id}/subscription`, {
    method: 'PUT',
    body: JSON.stringify(data),
  });
}

export async function fetchPlanImpactSummary(id: string, proposedModules: string[]): Promise<ApiResponse<PlanImpactSummary>> {
  return apiClient<PlanImpactSummary>(`/platformadmin/plans/${id}/impact-summary`, {
    method: 'POST',
    body: JSON.stringify(proposedModules),
  });
}

export async function applyPlanToRestaurants(id: string): Promise<ApiResponse<number>> {
  return apiClient<number>(`/platformadmin/plans/${id}/apply-to-restaurants`, {
    method: 'POST',
  });
}

export async function fetchPublicPlans(): Promise<ApiResponse<PublicPlan[]>> {
  return apiClient<PublicPlan[]>('/public/plans', { skipAuth: true });
}
