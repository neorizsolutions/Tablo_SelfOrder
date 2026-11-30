import { apiClient } from './client';
import type { ApiResponse } from '../../types/api';

export interface CounterModifierDto {
  id: string;
  name: string;
  price: number;
  isActive: boolean;
}

export interface CounterItemDto {
  id: string;
  name: string;
  description: string | null;
  price: number;
  imageUrl: string | null;
  isAvailable: boolean;
  stockTrackingEnabled: boolean;
  stockQuantity: number | null;
  availableStock: number | null;
  displayOrder: number;
  modifiers: CounterModifierDto[];
}

export interface CounterCategoryDto {
  id: string;
  name: string;
  displayOrder: number;
  items: CounterItemDto[];
}

export interface CounterMenuResponse {
  restaurantName: string;
  currency: string;
  taxRate: number;
  taxEnabled: boolean;
  serviceChargeRate: number;
  serviceChargeEnabled: boolean;
  categories: CounterCategoryDto[];
}

export interface CounterBillItemRequest {
  menuItemId: string;
  quantity: number;
  modifierIds?: string[];
}

export interface CounterPaymentDetail {
  method: 'Cash' | 'Card' | 'UPI';
  amount: number;
}

export interface SubmitCounterBillRequest {
  deferPayment?: boolean;
  fulfillmentType?: 0 | 1;
  items: CounterBillItemRequest[];
  amountTendered: number;
  customerName?: string;
  customerPhone?: string;
  idempotencyKey: string;
}

export interface CounterBillModifierDetailResponse {
  name: string;
  price: number;
}

export interface CounterBillItemDetailResponse {
  menuItemId: string;
  itemName: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  modifiers: CounterBillModifierDetailResponse[];
}

export interface CounterBillResponse {
  paymentStatus: string;
  createdAtUtc: string;
  payments: CounterPaymentDetail[];
  orderId: string;
  orderNumber: string;
  fulfillmentType?: string;
  publicOrderToken: string;
  restaurantId: string;
  restaurantName: string;
  restaurantAddress: string | null;
  restaurantPhone: string | null;
  restaurantLogoUrl: string | null;
  currency: string;
  subtotal: number;
  tax: number;
  serviceCharge: number;
  total: number;
  amountTendered: number;
  changeGiven: number;
  paymentMethod: string;
  cashierName: string | null;
  paidAtUtc: string;
  customerName: string | null;
  customerPhone: string | null;
  items: CounterBillItemDetailResponse[];
}

export const counterBillingApi = {
  getUnpaidBills: (): Promise<ApiResponse<CounterBillResponse[]>> => apiClient<CounterBillResponse[]>('/counter/billing/bills/unpaid'),
  collectPayment: (id: string, payments: CounterPaymentDetail[], cashTendered: number): Promise<ApiResponse<CounterBillResponse>> =>
    apiClient<CounterBillResponse>(`/counter/billing/bills/${id}/payments`, {
      method: 'POST', body: JSON.stringify({ payments, cashTendered }),
    }),
  getMenu: (): Promise<ApiResponse<CounterMenuResponse>> => {
    return apiClient<CounterMenuResponse>('/counter/billing/menu');
  },

  submitBill: (request: SubmitCounterBillRequest): Promise<ApiResponse<CounterBillResponse>> => {
    return apiClient<CounterBillResponse>('/counter/billing/submit', {
      method: 'POST',
      body: JSON.stringify(request),
    });
  },

  getBillById: (id: string): Promise<ApiResponse<CounterBillResponse>> => {
    return apiClient<CounterBillResponse>(`/counter/billing/bills/${id}`);
  },

  getBillByOrderNumber: (orderNumber: string): Promise<ApiResponse<CounterBillResponse>> => {
    return apiClient<CounterBillResponse>(`/counter/billing/bills/by-number/${encodeURIComponent(orderNumber)}`);
  },
};

