import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'
// Thêm các phép so như toBeInTheDocument() cho Vitest
import '@testing-library/jest-dom/vitest'

// Testing Library chỉ tự dọn khi Vitest bật globals; dọn tay để mỗi test bắt đầu với trang trống
afterEach(() => {
  cleanup()
})

// jsdom không có cuộn trang; ScrollRestoration gọi scrollTo mỗi lần đổi trang nên thay bằng hàm không làm gì.
// Test chạy trong môi trường Node (eslint.boundaries.test.ts) không có window
if (typeof window !== 'undefined') {
  window.scrollTo = () => undefined
}
