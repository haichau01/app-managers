import { useEffect, useRef } from 'react'

/** Khung hỏi khi thoát form chưa lưu (M11); xem useUnsavedChangesGuard. */
export function LeavePrompt({ onStay, onLeave }: { onStay: () => void; onLeave: () => void }) {
  const questionRef = useRef<HTMLParagraphElement>(null)

  // Khung hỏi vừa hiện: đưa focus vào câu hỏi để trình đọc màn hình đọc ngay
  useEffect(() => {
    questionRef.current?.focus()
  }, [])

  return (
    <section className="confirm-panel" aria-label="Thoát khi chưa lưu">
      <p ref={questionRef} tabIndex={-1}>
        Thay đổi chưa được lưu. Thoát thì mất các thay đổi này.
      </p>
      <div className="confirm-actions">
        <button type="button" className="button" onClick={onStay}>
          Ở lại
        </button>
        <button type="button" className="button button-danger" onClick={onLeave}>
          Thoát, bỏ thay đổi
        </button>
      </div>
    </section>
  )
}
