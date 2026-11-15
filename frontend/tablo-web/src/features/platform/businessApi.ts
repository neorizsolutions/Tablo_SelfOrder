import { apiClient } from '../../services/api/client';

export type BusinessKind = 'payment' | 'case' | 'follow-up';
export interface BusinessRecord {
  id: string;
  restaurantId: string;
  restaurantName: string;
  kind: BusinessKind;
  title: string;
  date: string;
  assignee: string | null;
  priority: string | null;
  notes: string | null;
  reference: string | null;
  amount: number | null;
  renewalDate: string | null;
  linkedCaseId: string | null;
  exceptionLogId: string | null;
  closed: boolean;
}

export interface Signup {
  id: string;
  name: string;
  createdUtc: string;
}

export const getBusinessRecords = () => apiClient<BusinessRecord[]>('/platformbusiness/records');
export const getSignups = () => apiClient<Signup[]>('/platformbusiness/signups');
export function saveBusinessRecord(payload: object, id?: string) {
  return apiClient<boolean>(id ? '/platformbusiness/records/' + id : '/platformbusiness/records', {
    method: id ? 'PUT' : 'POST',
    body: JSON.stringify(payload),
  });
}

export const utcToday = () => new Date().toISOString().slice(0, 10);
export const inr = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' });
