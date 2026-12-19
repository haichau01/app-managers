import { useEffect, useId, useRef, useState, type FocusEvent } from 'react'

/**
 * Nút mở một khung nhỏ dưới nó (Thêm ▾, Rửa xe ▾, tài khoản). Bấm ra ngoài hoặc Tab ra khỏi khung thì đóng;
 * Esc thì đóng và trả focus về nút để người dùng bàn phím không bị lạc.
 */
export function useDropdown() {
  const [isOpen, setIsOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const toggleRef = useRef<HTMLButtonElement>(null)
  const panelId = useId()

  useEffect(() => {
    if (!isOpen) {
      return
    }

    const closeOnOutsidePointer = (event: PointerEvent) => {
      if (!containerRef.current?.contains(event.target as Node)) {
        setIsOpen(false)
      }
    }
    const closeOnEscape = (event: KeyboardEvent) => {
      if (event.key === 'Escape') {
        setIsOpen(false)
        toggleRef.current?.focus()
      }
    }
    document.addEventListener('pointerdown', closeOnOutsidePointer)
    document.addEventListener('keydown', closeOnEscape)
    return () => {
      document.removeEventListener('pointerdown', closeOnOutsidePointer)
      document.removeEventListener('keydown', closeOnEscape)
    }
  }, [isOpen])

  return {
    isOpen,
    close: () => {
      setIsOpen(false)
    },
    containerProps: {
      ref: containerRef,
      // Tab ra khỏi khung thì đóng, để khung không đè lên nội dung phía dưới
      onBlur: (event: FocusEvent<HTMLDivElement>) => {
        if (!event.currentTarget.contains(event.relatedTarget)) {
          setIsOpen(false)
        }
      },
    },
    toggleProps: {
      ref: toggleRef,
      type: 'button' as const,
      'aria-expanded': isOpen,
      'aria-controls': panelId,
      onClick: () => {
        setIsOpen((current) => !current)
      },
    },
    panelProps: { id: panelId, hidden: !isOpen },
  }
}
