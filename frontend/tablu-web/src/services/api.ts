const BASE_URL = 'http://localhost:5130/api/v1';

export interface ApiResponse<T> {
  succeeded: boolean;
  data?: T;
  message?: string;
  errors?: Record<string, string[]>;
}

export async function fetchHealth(): Promise<ApiResponse<string>> {
  try {
    const response = await fetch(`${BASE_URL}/health`);
    if (!response.ok) {
      throw new Error(`HTTP error! status: ${response.status}`);
    }
    return await response.json();
  } catch (error) {
    return {
      succeeded: false,
      message: error instanceof Error ? error.message : 'Unknown connection error'
    };
  }
}

export async function fetchDbHealth(): Promise<ApiResponse<string>> {
  try {
    const response = await fetch(`${BASE_URL}/health/db`);
    if (!response.ok) {
      const data = await response.json().catch(() => null);
      if (data) return data;
      throw new Error(`HTTP error! status: ${response.status}`);
    }
    return await response.json();
  } catch (error) {
    return {
      succeeded: false,
      message: error instanceof Error ? error.message : 'Unknown connection error'
    };
  }
}

export async function fetchMockError(): Promise<ApiResponse<any>> {
  try {
    const response = await fetch(`${BASE_URL}/health/error`);
    const data = await response.json().catch(() => null);
    if (!response.ok) {
      if (data) return data;
      throw new Error(`HTTP error! status: ${response.status}`);
    }
    return data;
  } catch (error) {
    return {
      succeeded: false,
      message: error instanceof Error ? error.message : 'Unknown connection error'
    };
  }
}
