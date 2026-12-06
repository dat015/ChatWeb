import { sessionStore } from '../auth/sessionStore';
import { ApiError } from './apiError';

type HttpMethod = 'GET' | 'POST' | 'DELETE';

interface RequestOptions {
  body?: unknown;
  /** false cho các API không cần đăng nhập (login, register...). */
  auth?: boolean;
  signal?: AbortSignal;
}

/**
 * Lớp bọc fetch dùng chung (Facade): gắn token, đọc lỗi ProblemDetails,
 * và tự refresh token khi gặp 401 (đúng 1 lần, tránh lặp vô hạn).
 */
async function request<T>(method: HttpMethod, path: string, options: RequestOptions = {}, isRetry = false): Promise<T> {
  const { body, auth = true, signal } = options;

  const headers: Record<string, string> = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (auth) {
    const token = await sessionStore.getAccessToken();
    if (token) headers.Authorization = `Bearer ${token}`;
  }

  const response = await fetch(path, {
    method,
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
    credentials: 'same-origin',
    signal,
  });

  if (response.status === 401 && auth && !isRetry) {
    const refreshed = await sessionStore.refresh();
    if (refreshed) return request<T>(method, path, options, true);
  }

  if (!response.ok) throw await ApiError.fromResponse(response);
  if (response.status === 204) return undefined as T;
  return (await response.json()) as T;
}

export const http = {
  get: <T>(path: string, options?: Omit<RequestOptions, 'body'>) => request<T>('GET', path, options),
  post: <T>(path: string, body?: unknown, options?: Omit<RequestOptions, 'body'>) =>
    request<T>('POST', path, { ...options, body }),
  delete: <T = void>(path: string, options?: Omit<RequestOptions, 'body'>) => request<T>('DELETE', path, options),
};
