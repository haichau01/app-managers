import { cleanup, configure } from '@testing-library/react'
import { afterEach } from 'vitest'
// Thêm các phép so như toBeInTheDocument() cho Vitest
import '@testing-library/jest-dom/vitest'

// Test đầu của mỗi file phải nạp cả app; chạy song song nhiều file thì có lúc quá 1 giây mặc định
configure({ asyncUtilTimeout: 3000 })

// Testing Library chỉ tự dọn khi Vitest bật globals; dọn tay để mỗi test bắt đầu với trang trống
afterEach(() => {
  cleanup()
})

// Test chạy trong môi trường Node (eslint.boundaries.test.ts) không có window
if (typeof window !== 'undefined') {
  // jsdom không có cuộn trang; ScrollRestoration gọi scrollTo mỗi lần đổi trang nên thay bằng hàm không làm gì.
  window.scrollTo = () => undefined
  // jsdom không có matchMedia; test chạy như điện thoại (màn hẹp), không khớp truy vấn nào
  // Ép kiểu: app chỉ đọc matches, không cần các hàm cũ addListener, removeListener của kiểu đầy đủ
  window.matchMedia = (query) =>
    Object.assign(new EventTarget(), {
      matches: false,
      media: query,
      onchange: null,
    }) as MediaQueryList
}
