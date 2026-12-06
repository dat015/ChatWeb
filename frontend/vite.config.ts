import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const apiTarget = 'http://localhost:5080';

// Proxy: trình duyệt chỉ thấy 1 origin (localhost:5173) nên không cần CORS,
// và cookie refresh token (SameSite=Strict) hoạt động bình thường.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': apiTarget,
      '/hubs': { target: apiTarget, ws: true },
    },
  },
});
