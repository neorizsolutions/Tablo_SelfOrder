export const ENV = {
  API_BASE_URL: import.meta.env.VITE_API_BASE_URL || (import.meta.env.DEV ? 'http://localhost:5130/api/v1' : '/api/v1'),
  SIGNALR_BASE_URL: import.meta.env.VITE_SIGNALR_BASE_URL || (import.meta.env.DEV ? 'http://localhost:5130' : ''),
};
