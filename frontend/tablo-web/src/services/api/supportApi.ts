import { apiClient } from './client';
import type { ApiResponse, PagedResponse } from '../../types/api';
export interface SupportConversation { restaurantId: string; restaurantName: string; lastMessage: string | null; updatedUtc: string | null; }
export interface SupportMessage { id: string; restaurantId: string; senderId: string; senderName: string; fromSupport: boolean; body: string; createdUtc: string; }
export const supportApi = {
  conversations: (page: number, search: string): Promise<ApiResponse<PagedResponse<SupportConversation>>> => apiClient(`/support/conversations?page=${page}&pageSize=20&search=${encodeURIComponent(search)}`),
  messages: (id: string, page: number): Promise<ApiResponse<PagedResponse<SupportMessage>>> => apiClient(`/support/messages?restaurantId=${encodeURIComponent(id)}&page=${page}&pageSize=50`),
  send: (id: string, body: string, clientMessageId: string): Promise<ApiResponse<SupportMessage>> => apiClient(`/support/messages?restaurantId=${encodeURIComponent(id)}`, { method: 'POST', body: JSON.stringify({ body, clientMessageId }) }),
};
