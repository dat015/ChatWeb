import type { AuthResponse, CurrentUser } from '../api/types';

export interface Session {
  accessToken: string;
  /** epoch milliseconds */
  expiresAt: number;
  user: CurrentUser;
}

type SessionListener = (session: Session | null) => void;

/** Làm mới token sớm hơn hạn 30 giây để request đang bay không bị hết hạn giữa chừng. */
const REFRESH_MARGIN_MS = 30_000;
const REFRESH_LOCK_NAME = 'chatweb-auth-refresh';

/*
 * Kho phiên đăng nhập (Singleton + Observer).
 * - Access token chỉ nằm trong BỘ NHỚ, không lưu localStorage => mã độc XSS khó lấy trộm hơn.
 *   F5 trang thì gọi /refresh (cookie HttpOnly) để lấy token mới.
 * - "Single-flight": 10 request cùng gặp token hết hạn chỉ tạo ra 1 lần gọi /refresh.
 * - Web Locks: nhiều tab cùng refresh thì xếp hàng, tránh dùng 1 refresh token 2 lần.
 */
let current: Session | null = null;
let refreshInFlight: Promise<Session | null> | null = null;
const listeners = new Set<SessionListener>();

function setSession(next: Session | null): void {
  current = next;
  listeners.forEach((listener) => listener(next));
}

function toSession(response: AuthResponse): Session {
  return {
    accessToken: response.accessToken,
    expiresAt: Date.parse(response.accessTokenExpiresAt),
    user: response.user,
  };
}

async function requestRefresh(): Promise<Session | null> {
  const response = await fetch('/api/auth/refresh', { method: 'POST', credentials: 'same-origin' });
  if (!response.ok) {
    setSession(null);
    return null;
  }

  const session = toSession((await response.json()) as AuthResponse);
  setSession(session);
  return session;
}

function withCrossTabLock<T>(task: () => Promise<T>): Promise<T> {
  return 'locks' in navigator ? navigator.locks.request(REFRESH_LOCK_NAME, task) : task();
}

function refresh(): Promise<Session | null> {
  refreshInFlight ??= withCrossTabLock(requestRefresh).finally(() => {
    refreshInFlight = null;
  });
  return refreshInFlight;
}

async function getAccessToken(): Promise<string | null> {
  if (current && current.expiresAt - Date.now() > REFRESH_MARGIN_MS) {
    return current.accessToken;
  }
  return (await refresh())?.accessToken ?? null;
}

export const sessionStore = {
  get: (): Session | null => current,
  signIn: (response: AuthResponse): void => setSession(toSession(response)),
  clear: (): void => setSession(null),
  refresh,
  getAccessToken,
  subscribe(listener: SessionListener): () => void {
    listeners.add(listener);
    return () => {
      listeners.delete(listener);
    };
  },
};
