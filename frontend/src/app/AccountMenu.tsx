import { useEffect, useId, useRef, useState } from 'react'
import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { useSession } from '../features/auth/session'
import { appPages } from './pages'
import './AccountMenu.css'

/**
 * Tên người dùng ở góc phải menu ngang của chủ tiệm, bấm mở Đổi mật khẩu, Đăng xuất (T20, chốt 05/12/2026):
 * menu ngang ở mục 3.2 không có mục Thêm nên cần chỗ cho hai việc này.
 */
export function AccountMenu() {
  const { user } = useSession()
  const [isOpen, setIsOpen] = useState(false)
  const containerRef = useRef<HTMLDivElement>(null)
  const toggleRef = useRef<HTMLButtonElement>(null)
  const panelId = useId()

  useEffect(() => {
    if (!isOpen) {
      return
    }

    // Bấm ra ngoài thì đóng; Esc thì đóng và trả focus về nút để người dùng bàn phím không bị lạc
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

  return (
    <div
      className="account-menu"
      ref={containerRef}
      onBlur={(event) => {
        // Tab ra khỏi menu thì đóng, để khung không đè lên nội dung phía dưới
        if (!event.currentTarget.contains(event.relatedTarget)) {
          setIsOpen(false)
        }
      }}
    >
      <button
        ref={toggleRef}
        type="button"
        className="account-menu-toggle"
        aria-expanded={isOpen}
        // Nói rõ nút mở menu tài khoản; tên đọc vẫn chứa đúng chữ đang hiện
        aria-label={`Tài khoản ${user.displayName}`}
        aria-controls={panelId}
        onClick={() => {
          setIsOpen((current) => !current)
        }}
      >
        {user.displayName}
      </button>
      <div id={panelId} className="account-menu-panel" hidden={!isOpen}>
        <Link
          className="account-menu-item"
          to={appPages.changePassword.path}
          onClick={() => {
            setIsOpen(false)
          }}
        >
          {appPages.changePassword.title}
        </Link>
        <LogoutButton className="account-menu-item" />
      </div>
    </div>
  )
}
