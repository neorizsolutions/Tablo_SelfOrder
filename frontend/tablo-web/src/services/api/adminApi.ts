import { apiClient } from './client';
import { ENV } from '../../app/config/env';
import { authStorage } from '../storage/authStorage';
import type { ApiResponse, PagedResponse } from '../../types/api';

// ── Reports types ──────────────────────────────────────────────────────────
export interface PopularItem {
  itemName: string;
  quantity: number;
  totalSales: number;
}

export interface PaymentSummary {
  gateway: string;
  totalAmount: number;
  count: number;
}

export interface DailySale {
  date: string;
  sales: number;
  ordersCount: number;
}

export interface CategorySales {
  categoryName: string;
  quantitySold: number;
  revenue: number;
  percentageOfSales: number;
}

export interface OrderStatusDistribution {
  status: string;
  count: number;
}

export interface InventorySummary {
  totalStockTrackedItems: number;
  availableItems: number;
  lowStockItems: number;
  outOfStockItems: number;
}

export interface InventoryAlert {
  itemName: string;
  currentAvailableStock: number;
  lowStockThreshold: number;
  status: string;
}

export interface HourlyActivity {
  hourOfDay: number;
  ordersCount: number;
}

export interface ReportsSummary {
  totalRevenue: number;
  totalOrders: number;
  completedOrders: number;
  pendingOrders: number;
  popularItems: PopularItem[];
  paymentSummary: PaymentSummary[];
  dailySales: DailySale[];
  averageOrderValue: number;
  cancelledOrders: number;
  totalItemsSold: number;
  categorySales: CategorySales[];
  orderStatusDistribution: OrderStatusDistribution[];
  inventorySummary: InventorySummary;
  inventoryAlerts: InventoryAlert[];
  hourlyActivity: HourlyActivity[];
  cashRevenue?: number;
  onlineRevenue?: number;
  counterOrdersCount?: number;
  onlineOrdersCount?: number;
}

// ── Menu types ─────────────────────────────────────────────────────────────
export interface MenuCategory {
  id: string;
  name: string;
  description: string | null;
  displayOrder: number;
}

export interface MenuModifier {
  id: string;
  menuItemId: string;
  name: string;
  price: number;
  isActive: boolean;
}

export interface MenuItem {
  id: string;
  menuCategoryId: string;
  name: string;
  description: string | null;
  price: number;
  image: string | null;
  isAvailable: boolean;
  isActive: boolean;
  displayOrder: number;
  stockTrackingEnabled: boolean;
  stockQuantity: number | null;
  lowStockThreshold: number | null;
  reservedQuantity?: number;
  availableQuantity?: number | null;
  modifiers: MenuModifier[];
}

export interface StockAdjustmentLog {
  id: string;
  menuItemId: string;
  itemName: string;
  previousQuantity: number;
  newQuantity: number;
  delta: number;
  reason: string;
  notes: string | null;
  actorRole: string;
  timestampUtc: string;
}

// ── Order types ────────────────────────────────────────────────────────────
export interface OrderItem {
  id: string;
  menuItemId: string;
  itemName: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
}

export interface OrderResponse {
  id: string;
  orderNumber: string;
  status: string;
  subtotal: number;
  discount: number;
  tax: number;
  serviceCharge: number;
  total: number;
  restaurantId: string;
  restaurantTableId: string | null;
  channel: string;
  fulfillmentType: string;
  paymentStatus: string;
  items: OrderItem[];
  createdAtUtc: string;
  publicOrderToken: string;
  customerName?: string;
  customerPhone?: string;
  billProcessed: boolean;
  billProcessedAtUtc?: string;
}

export interface PlatformOrderResponse extends OrderResponse {
  restaurantName: string;
}

// ── Restaurant Settings types ────────────────────────────────────────────────
export interface RestaurantSettings {
  id: string;
  restaurantId: string;
  currency: string;
  timezone: string;
  orderingEnabled: boolean;
  taxEnabled: boolean;
  taxRate: number;
  serviceChargeEnabled: boolean;
  serviceChargeRate: number;
  /** True if Razorpay API key + secret are configured. Actual credentials are never returned. */
  paymentConfigured: boolean;
  /** The payment provider name (e.g. 'Razorpay'), if configured. */
  paymentProvider: string | null;
  qrToken?: string;
  enabledModules?: string[];
}

// ── Restaurant Profile types ──────────────────────────────────────────────────
export interface RestaurantProfile {
  id: string;
  name: string;
  address: string | null;
  phone: string | null;
  logo: string | null;
}

// ── Admin API Client Wrapper ────────────────────────────────────────────────
export const adminApi = {
  // ── Reports ──────────────────────────────────────────────────────────────
  async getReportsSummary(startDate: string, endDate: string): Promise<ApiResponse<ReportsSummary>> {
    return apiClient<ReportsSummary>(`/reports/summary?startDate=${encodeURIComponent(startDate)}&endDate=${encodeURIComponent(endDate)}`);
  },

  async exportReportsExcel(startDate: string, endDate: string): Promise<Blob> {
    const url = `${ENV.API_BASE_URL}/reports/export?startDate=${encodeURIComponent(startDate)}&endDate=${encodeURIComponent(endDate)}`;
    const headers: Record<string, string> = {};
    const token = authStorage.getAccessToken();
    if (token) {
      headers['Authorization'] = `Bearer ${token}`;
    }
    const response = await fetch(url, { headers });
    if (!response.ok) {
      throw new Error(`Failed to export reports: ${response.statusText}`);
    }
    return response.blob();
  },

  // ── Orders ───────────────────────────────────────────────────────────────
  async getOrders(page: number = 1, pageSize: number = 20, date?: string, startUtc?: string, endUtc?: string): Promise<ApiResponse<PagedResponse<OrderResponse>>> {
    return apiClient<PagedResponse<OrderResponse>>(`/orders?page=${page}&pageSize=${pageSize}${date ? "&date=" + encodeURIComponent(date) : ""}${startUtc ? "&startUtc=" + encodeURIComponent(startUtc) : ""}${endUtc ? "&endUtc=" + encodeURIComponent(endUtc) : ""}`);
  },

  async getOrderById(id: string): Promise<ApiResponse<OrderResponse>> {
    return apiClient<OrderResponse>(`/orders/${encodeURIComponent(id)}`);
  },

  async acceptOrder(id: string): Promise<ApiResponse<OrderResponse>> {
    return apiClient<OrderResponse>(`/orders/${encodeURIComponent(id)}/accept`, {
      method: 'POST',
    });
  },

  async serveOrder(id: string): Promise<ApiResponse<OrderResponse>> {
    return apiClient<OrderResponse>(`/orders/${encodeURIComponent(id)}/serve`, {
      method: 'POST',
    });
  },

  async cancelOrder(id: string): Promise<ApiResponse<OrderResponse>> {
    return apiClient<OrderResponse>(`/orders/${encodeURIComponent(id)}/cancel`, {
      method: 'POST',
    });
  },

  // ── Categories ───────────────────────────────────────────────────────────
  async getCategories(): Promise<ApiResponse<MenuCategory[]>> {
    return apiClient<MenuCategory[]>('/menu/categories');
  },

  async createCategory(payload: { name: string; description?: string; displayOrder?: number }): Promise<ApiResponse<MenuCategory>> {
    return apiClient<MenuCategory>('/menu/categories', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  async updateCategory(id: string, payload: { name: string; description?: string; displayOrder?: number }): Promise<ApiResponse<MenuCategory>> {
    return apiClient<MenuCategory>(`/menu/categories/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    });
  },

  async deleteCategory(id: string): Promise<ApiResponse<void>> {
    return apiClient<void>(`/menu/categories/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    });
  },

  // ── Menu Items ───────────────────────────────────────────────────────────
  async getItems(): Promise<ApiResponse<MenuItem[]>> {
    return apiClient<MenuItem[]>('/menu/items');
  },

  async createItem(payload: {
    menuCategoryId: string;
    name: string;
    description?: string;
    price: number;
    image?: string;
    isAvailable?: boolean;
    displayOrder?: number;
    stockTrackingEnabled?: boolean;
    stockQuantity?: number | null;
    lowStockThreshold?: number | null;
  }): Promise<ApiResponse<MenuItem>> {
    return apiClient<MenuItem>('/menu/items', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  async updateItem(id: string, payload: {
    menuCategoryId: string;
    name: string;
    description?: string;
    price: number;
    image?: string;
    isAvailable?: boolean;
    isActive?: boolean;
    displayOrder?: number;
    stockTrackingEnabled?: boolean;
    stockQuantity?: number | null;
    lowStockThreshold?: number | null;
  }): Promise<ApiResponse<MenuItem>> {
    return apiClient<MenuItem>(`/menu/items/${encodeURIComponent(id)}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    });
  },

  async deleteItem(id: string): Promise<ApiResponse<void>> {
    return apiClient<void>(`/menu/items/${encodeURIComponent(id)}`, {
      method: 'DELETE',
    });
  },

  async setItemAvailability(id: string, isAvailable: boolean): Promise<ApiResponse<MenuItem>> {
    return apiClient<MenuItem>(`/menu/items/${encodeURIComponent(id)}/availability`, {
      method: 'POST',
      body: JSON.stringify({ isAvailable }),
    });
  },

  async uploadItemImage(id: string, file: File): Promise<ApiResponse<MenuItem>> {
    const formData = new FormData();
    formData.append('file', file);
    return apiClient<MenuItem>(`/menu/items/${encodeURIComponent(id)}/image`, {
      method: 'POST',
      body: formData,
    });
  },

  async deleteItemImage(id: string): Promise<ApiResponse<MenuItem>> {
    return apiClient<MenuItem>(`/menu/items/${encodeURIComponent(id)}/image`, {
      method: 'DELETE',
    });
  },

  // ── Menu Modifiers ───────────────────────────────────────────────────────
  async addModifier(menuItemId: string, payload: { name: string; price: number; isActive?: boolean }): Promise<ApiResponse<MenuModifier>> {
    return apiClient<MenuModifier>(`/menu/items/${encodeURIComponent(menuItemId)}/modifiers`, {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  async updateModifier(menuItemId: string, modifierId: string, payload: { name: string; price: number; isActive: boolean }): Promise<ApiResponse<MenuModifier>> {
    return apiClient<MenuModifier>(`/menu/items/${encodeURIComponent(menuItemId)}/modifiers/${encodeURIComponent(modifierId)}`, {
      method: 'PUT',
      body: JSON.stringify(payload),
    });
  },

  async deleteModifier(menuItemId: string, modifierId: string): Promise<ApiResponse<void>> {
    return apiClient<void>(`/menu/items/${encodeURIComponent(menuItemId)}/modifiers/${encodeURIComponent(modifierId)}`, {
      method: 'DELETE',
    });
  },

  // ── Settings ─────────────────────────────────────────────────────────────
  async setOrderingStatus(enabled: boolean): Promise<ApiResponse<boolean>> {
    return apiClient<boolean>('/settings/ordering-status', {
      method: 'PUT',
      body: JSON.stringify({ enabled }),
    });
  },

  async getSettings(): Promise<ApiResponse<RestaurantSettings>> {
    return apiClient<RestaurantSettings>('/settings');
  },

  async updateSettings(payload: {
    currency: string;
    timezone: string;
    orderingEnabled: boolean;
    taxEnabled: boolean;
    taxRate: number;
    serviceChargeEnabled: boolean;
    serviceChargeRate: number;
    // Payment credentials — optional, write-only. Leave undefined/empty to preserve existing.
    paymentProvider?: string;
    paymentApiKey?: string;
    paymentApiSecret?: string;
    paymentWebhookSecret?: string;
  }): Promise<ApiResponse<RestaurantSettings>> {
    return apiClient<RestaurantSettings>('/settings', {
      method: 'PUT',
      body: JSON.stringify(payload),
    });
  },

  // ── Restaurant Profile ───────────────────────────────────────────────────
  async getProfile(): Promise<ApiResponse<RestaurantProfile>> {
    return apiClient<RestaurantProfile>('/restaurants/me');
  },

  updateProfile(data: Partial<RestaurantProfile>): Promise<ApiResponse<RestaurantProfile>> {
    return apiClient<RestaurantProfile>('/restaurants/me', {
      method: 'PUT',
      body: JSON.stringify(data),
    });
  },

  uploadProfileLogo(file: File): Promise<ApiResponse<RestaurantProfile>> {
    const formData = new FormData();
    formData.append('file', file);
    return apiClient<RestaurantProfile>('/restaurants/me/logo', {
      method: 'POST',
      body: formData,
    });
  },

  removeProfileLogo(): Promise<ApiResponse<RestaurantProfile>> {
    return apiClient<RestaurantProfile>('/restaurants/me/logo', {
      method: 'DELETE',
    });
  },

  // ── Stock Adjustments ────────────────────────────────────────────────────
  async adjustStock(id: string, payload: {
    newQuantity?: number;
    delta?: number;
    reason: string;
    notes?: string;
  }): Promise<ApiResponse<MenuItem>> {
    return apiClient<MenuItem>(`/menu/items/${encodeURIComponent(id)}/adjust-stock`, {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },

  async getStockAdjustments(menuItemId?: string): Promise<ApiResponse<StockAdjustmentLog[]>> {
    const query = menuItemId ? `?menuItemId=${encodeURIComponent(menuItemId)}` : '';
    return apiClient<StockAdjustmentLog[]>(`/menu/items/stock-adjustments${query}`);
  },

  // ── Platform Admin ───────────────────────────────────────────────────────
  async getPlatformOrders(): Promise<ApiResponse<PlatformOrderResponse[]>> {
    return apiClient<PlatformOrderResponse[]>('/platformadmin/orders');
  },
};

