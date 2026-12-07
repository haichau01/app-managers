import type { ReactNode } from 'react'

/** Khung biểu tượng nét 24 px dùng chung (menu dưới, trang Thêm, Cài đặt, ô mật khẩu); chỉ để nhìn, nhãn chữ đã đủ nghĩa. */
export function StrokeIcon({ children }: { children: ReactNode }) {
  return (
    <svg
      viewBox="0 0 24 24"
      width="24"
      height="24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.8"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      {children}
    </svg>
  )
}
