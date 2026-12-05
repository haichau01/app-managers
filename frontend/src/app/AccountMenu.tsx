import { useEffect, useId, useRef, useState } from 'react'
import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { useSession } from '../features/auth/session'
import { appPages, menuPages } from './pages'
import './AccountMenu.css'

/**
 * Mục "Thêm" ở góc phải menu ngang của chủ tiệm, bấm mở Đổi mật khẩu, Đăng xuất (T20, sửa 05/12/2026):
 * menu ngang ở mục 3.2 không có chỗ cho hai việc này. Dùng chữ "Thêm" như menu dưới trên điện thoại
 * để người dùng tìm cùng một chỗ trên mọi máy; tên người đang đăng nhập nằm trong khung mở ra.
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
        aria-controls={panelId}
        onClick={() => {
          setIsOpen((current) => !current)
        }}
      >
        {menuPages.more.title}
        <span className="account-menu-arrow" aria-hidden="true">
          ▾
        </span>
      </button>
      <div id={panelId} className="account-menu-panel" hidden={!isOpen}>
        <p className="account-menu-user">
          Đang đăng nhập
          <strong>{user.displayName}</strong>
        </p>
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
