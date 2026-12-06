import { useEffect, useRef, type ReactNode } from 'react'
import './Sheet.css'

interface SheetProps {
  title: string
  onClose: () => void
  children: ReactNode
}

/**
 * Bảng trượt (mục 7.0): điện thoại trượt lên từ cạnh dưới, máy tính là hộp thoại giữa màn. Mở thì đưa focus vào bảng,
 * Esc hay ✕ thì đóng, đóng xong trả focus về chỗ cũ.
 */
export function Sheet({ title, onClose, children }: SheetProps) {
  const panelRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const previouslyFocused = document.activeElement
    panelRef.current?.focus()
    return () => {
      if (previouslyFocused instanceof HTMLElement) {
        previouslyFocused.focus()
      }
    }
  }, [])

  return (
    <div
      className="sheet-backdrop"
      onKeyDown={(event) => {
        if (event.key === 'Escape') {
          onClose()
        }
      }}
    >
      <div
        ref={panelRef}
        className="sheet"
        role="dialog"
        aria-modal="true"
        aria-label={title}
        tabIndex={-1}
      >
        <div className="sheet-header">
          <h2 className="sheet-title">{title}</h2>
          <button type="button" className="button icon-button" aria-label="Đóng" onClick={onClose}>
            ✕
          </button>
        </div>
        {children}
      </div>
    </div>
  )
}
