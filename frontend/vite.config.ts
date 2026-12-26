import react from '@vitejs/plugin-react'
import { VitePWA } from 'vite-plugin-pwa'
import { defineConfig } from 'vitest/config'

// Địa chỉ backend khi chạy `dotnet run` (launchSettings.json của AppManagers.Host)
const backendUrl = 'http://localhost:5054'

export default defineConfig({
  plugins: [
    react(),
    // F38: lưu vỏ app (HTML, JS, CSS, phông) để mở được khi mất mạng; không lưu /api (dữ liệu luôn hỏi máy chủ).
    // Bản mới tự cài ngầm, không tải lại trang đang mở: đơn đang nhập và mã lần thanh toán nằm ở IndexedDB nên không mất
    VitePWA({
      registerType: 'autoUpdate',
      injectRegister: 'script-defer',
      includeAssets: ['icon.svg', 'apple-touch-icon.png'],
      manifest: {
        name: 'Quản lý rửa xe',
        short_name: 'Rửa xe',
        lang: 'vi',
        start_url: '/',
        display: 'standalone',
        background_color: '#f5f7fa',
        theme_color: '#1565c0',
        icons: [
          { src: '/icon.svg', sizes: 'any', type: 'image/svg+xml', purpose: 'any' },
          { src: '/icon-192.png', sizes: '192x192', type: 'image/png', purpose: 'any' },
          { src: '/icon-512.png', sizes: '512x512', type: 'image/png', purpose: 'any' },
          {
            src: '/icon-maskable-512.png',
            sizes: '512x512',
            type: 'image/png',
            purpose: 'maskable',
          },
        ],
      },
      workbox: {
        // woff2 đủ cho mọi trình duyệt app hỗ trợ; bỏ woff để bản lưu nhẹ hơn
        globPatterns: ['**/*.{js,css,html,svg,woff2}'],
        navigateFallback: '/index.html',
        navigateFallbackDenylist: [/^\/api\//],
        runtimeCaching: [],
        cleanupOutdatedCaches: true,
        clientsClaim: true,
        skipWaiting: true,
      },
    }),
  ],
  server: {
    // Lúc lập trình, Vite chuyển /api sang backend nên React luôn gọi đường dẫn tương đối,
    // không cần CORS
    proxy: {
      '/api/': backendUrl,
    },
  },
  test: {
    environment: 'jsdom',
    // Đơn đang nhập lưu ở IndexedDB (F38); jsdom không có nên dùng bản giả trong bộ nhớ
    setupFiles: ['fake-indexeddb/auto', './src/test/setup.ts'],
  },
})
