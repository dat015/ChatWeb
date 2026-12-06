import { http } from '../../shared/api/httpClient';
import type { AuthResponse, LoginRequest, RegisterRequest } from '../../shared/api/types';

export const authApi = {
  login: (request: LoginRequest) => http.post<AuthResponse>('/api/auth/login', request, { auth: false }),
  register: (request: RegisterRequest) => http.post<AuthResponse>('/api/auth/register', request, { auth: false }),
  logout: () => http.post<void>('/api/auth/logout', undefined, { auth: false }),
};
