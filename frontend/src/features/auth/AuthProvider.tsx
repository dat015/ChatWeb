import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import type { LoginRequest, RegisterRequest } from '../../shared/api/types';
import { sessionStore, type Session } from '../../shared/auth/sessionStore';
import { AuthContext, type AuthContextValue } from './AuthContext';
import { authApi } from './authApi';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [session, setSession] = useState<Session | null>(sessionStore.get());
  const [restoring, setRestoring] = useState(true);

  // Đồng bộ với sessionStore: refresh thất bại ở bất kỳ đâu => tự động về trạng thái chưa đăng nhập.
  useEffect(() => sessionStore.subscribe(setSession), []);

  // F5 trang: thử khôi phục phiên từ cookie refresh token.
  useEffect(() => {
    sessionStore
      .refresh()
      .catch(() => null)
      .finally(() => setRestoring(false));
  }, []);

  const login = useCallback(async (request: LoginRequest) => {
    sessionStore.signIn(await authApi.login(request));
  }, []);

  const register = useCallback(async (request: RegisterRequest) => {
    sessionStore.signIn(await authApi.register(request));
  }, []);

  const logout = useCallback(async () => {
    try {
      await authApi.logout();
    } finally {
      // Kể cả khi gọi API lỗi (mất mạng) vẫn xóa phiên ở client.
      sessionStore.clear();
    }
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      status: session ? 'authenticated' : restoring ? 'loading' : 'anonymous',
      user: session?.user ?? null,
      login,
      register,
      logout,
    }),
    [session, restoring, login, register, logout],
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
