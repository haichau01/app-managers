import { cleanup } from '@testing-library/react'
import { afterEach } from 'vitest'
// Thêm các phép so như toBeInTheDocument() cho Vitest
import '@testing-library/jest-dom/vitest'

// Testing Library chỉ tự dọn khi Vitest bật globals; dọn tay để mỗi test bắt đầu với trang trống
afterEach(() => {
  cleanup()
})
