export interface ApiResponse<T = unknown> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}

export interface PagedResponse<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
