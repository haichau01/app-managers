import { useIsMutating } from '@tanstack/react-query'
import { useEffect, useRef, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { CloseIcon } from '../CloseIcon'
import './Sheet.css'

// Phần tử gốc React vẽ app vào (main.tsx)
const appRootId = 'root'

interface SheetProps {
  title: string
  onClose: () => void
  children: ReactNode
}

/**
 * Bảng trượt (mục 7.0): điện thoại trượt lên từ cạnh dưới, máy tính là hộp thoại giữa màn. Mở thì đưa focus vào bảng,
 * Esc hay ✕ thì đóng, đóng xong trả focus về chỗ cũ. Bảng vẽ ngoài khung app và khoá khung app (inert), để phím Tab và
 * trình đọc màn hình không ra phần trang phía sau (mục 8).
 */
export function Sheet({ title, onClose, children }: SheetProps) {
  const panelRef = useRef<HTMLDivElement>(null)
  // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy câu lỗi (mục 7.0)
  const isSaving = useIsMutating() > 0
  const closeUnlessSaving = () => {
    if (!isSaving) {
      onClose()
    }
  }

  useEffect(() => {
    const previouslyFocused = document.activeElement
    const appRoot = document.getElementById(appRootId)
    appRoot?.setAttribute('inert', '')
    panelRef.current?.focus()
    return () => {
      if (document.querySelector('.sheet') === null) {
        appRoot?.removeAttribute('inert')
      }
      if (previouslyFocused instanceof HTMLElement) {
        previouslyFocused.focus()
      }
    }
  }, [])

  return createPortal(
    <div
      className="sheet-backdrop"
      onKeyDown={(event) => {
        if (event.key === 'Escape') {
          // Bảng mở từ một bảng khác: chỉ đóng bảng trên cùng
          event.stopPropagation()
          closeUnlessSaving()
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
          <button
            type="button"
            className="icon-button-plain"
            aria-label="Đóng"
            onClick={closeUnlessSaving}
          >
            <CloseIcon />
          </button>
        </div>
        {children}
      </div>
    </div>,
    document.body,
  )
}
