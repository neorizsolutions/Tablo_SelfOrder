export interface ApiResponse<T = unknown> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}
