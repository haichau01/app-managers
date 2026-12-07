import { useEffect, useRef, type ReactNode } from 'react'

interface ConfirmPanelProps {
  /** Tên khung cho trình đọc màn hình, ví dụ "Đơn đang nhập". */
  label: string
  question: ReactNode
  /** Các nút trả lời, xếp trong confirm-actions. */
  children: ReactNode
}

/**
 * Khung hỏi lại ngay trong trang. Mở ra thì đưa focus vào câu hỏi: trình đọc màn hình đọc đang được hỏi gì,
 * và trang cuộn tới khung khi nút vừa bấm ở xa (mục 7.0, 8.3).
 */
export function ConfirmPanel({ label, question, children }: ConfirmPanelProps) {
  const questionRef = useRef<HTMLParagraphElement>(null)

  useEffect(() => {
    questionRef.current?.focus()
  }, [])

  return (
    <section className="confirm-panel" aria-label={label}>
      <p ref={questionRef} tabIndex={-1}>
        {question}
      </p>
      {children}
    </section>
  )
}
