import path from 'node:path'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      '@': path.resolve(import.meta.dirname, './src'),
    },
  },
  build: {
    rolldownOptions: {
      output: {
        codeSplitting: {
          groups: [
            // React và React Router dùng ở mọi trang, ít đổi giữa các lần build: tách riêng để chunk chính dưới
            // 500 kB và trình duyệt giữ lại được trong cache khi chỉ code của ứng dụng thay đổi.
            {
              name: 'react-vendor',
              test: /[\\/]node_modules[\\/](react|react-dom|react-router|scheduler)[\\/]/,
            },
          ],
        },
      },
    },
  },
  server: {
    proxy: {
      // Chuyển tiếp mọi lời gọi API sang backend khi chạy dev.
      '/api': {
        target: 'http://localhost:5179',
        changeOrigin: true,
      },
    },
  },
})
