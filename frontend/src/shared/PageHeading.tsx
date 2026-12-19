import { useEffect, useRef } from 'react'

// Tên app khi chưa có tên tiệm (M01)
export const appName = 'Quản lý rửa xe'

/**
 * Tiêu đề trang: đặt tên tab và đưa focus về tiêu đề khi mở trang,
 * để trình đọc màn hình đọc tên trang mới thay vì im lặng ở menu.
 */
export function PageHeading({ title, className }: { title: string; className?: string }) {
  const headingRef = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    document.title = `${title} – ${appName}`
    // Không cuộn theo: bấm Back phải về đúng chỗ đang xem (mục 3.3)
    headingRef.current?.focus({ preventScroll: true })
  }, [title])

  return (
    <h1 ref={headingRef} tabIndex={-1} className={className}>
      {title}
    </h1>
  )
}
