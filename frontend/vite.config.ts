import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

// Địa chỉ backend khi chạy `dotnet run` (launchSettings.json của AppManagers.Host)
const backendUrl = 'http://localhost:5054'

export default defineConfig({
  plugins: [react()],
  server: {
    // Lúc lập trình, Vite chuyển /api sang backend nên React luôn gọi đường dẫn tương đối,
    // không cần CORS (mục 8 thiết kế source base)
    proxy: {
      '/api/': backendUrl,
    },
  },
  test: {
    environment: 'jsdom',
    setupFiles: ['./src/test/setup.ts'],
  },
})
