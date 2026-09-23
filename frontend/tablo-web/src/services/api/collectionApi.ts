import { apiClient } from './client';
import type { ApiResponse } from '../../types/api';

export interface BarcodeOrderResponse {
  orderNumber: string;
  restaurantName: string;
  tableNumber: string | null;
  status: string;
  paymentStatus: string;
  subtotal: number;
  tax: number;
  serviceCharge: number;
  discount: number;
  total: number;
  items: {
    itemName: string;
    quantity: number;
    selectedModifiersJson?: string;
    lineTotal: number;
  }[];
  customerName?: string;
  customerPhone?: string;
  createdAtUtc: string;
  billProcessed: boolean;
  billProcessedAtUtc?: string;
  restaurantAddress?: string;
  restaurantPhone?: string;
  restaurantLogoUrl?: string;
}

export const collectionApi = {
  async getOrderByBarcode(token: string): Promise<ApiResponse<BarcodeOrderResponse>> {
    return apiClient<BarcodeOrderResponse>(`/orders/barcode/${token}`);
  },
  async processOrderByBarcode(token: string): Promise<ApiResponse<BarcodeOrderResponse>> {
    return apiClient<BarcodeOrderResponse>(`/orders/barcode/${token}/process`, {
      method: 'POST'
    });
  }
};
