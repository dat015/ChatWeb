import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { FullPageSpinner } from '../../shared/ui/Spinner';
import { useAuth } from './AuthContext';

interface LocationState {
  from?: { pathname: string };
}

/** Trang cần đăng nhập: chưa đăng nhập thì chuyển về /login, nhớ trang đang muốn vào. */
export function RequireAuth({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  const location = useLocation();

  if (status === 'loading') return <FullPageSpinner />;
  if (status === 'anonymous') return <Navigate to="/login" replace state={{ from: location } satisfies LocationState} />;
  return children;
}

/** Trang chỉ dành cho khách (login/register): đã đăng nhập thì quay lại trang trước đó. */
export function GuestOnly({ children }: { children: ReactNode }) {
  const { status } = useAuth();
  const location = useLocation();
  const from = (location.state as LocationState | null)?.from?.pathname ?? '/';

  if (status === 'loading') return <FullPageSpinner />;
  if (status === 'authenticated') return <Navigate to={from} replace />;
  return children;
}
