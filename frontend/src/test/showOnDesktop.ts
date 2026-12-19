import { vi } from 'vitest'

/** Mặc định test chạy như điện thoại. Gọi trước khi mở app để có bố cục máy tính; trả lại bằng `vi.restoreAllMocks()`. */
export function showOnDesktop() {
  const phoneMatchMedia = window.matchMedia.bind(window)
  vi.spyOn(window, 'matchMedia').mockImplementation((query) =>
    Object.assign(phoneMatchMedia(query), { matches: query === '(min-width: 1200px)' }),
  )
}
