import { useEffect, useId, useRef, useState } from 'react'
import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { nameInitial } from '../features/auth/nameInitial'
import { useSession } from '../features/auth/session'
import { SignedInAs } from '../features/auth/SignedInAs'
import { appPages } from './pages'
import './AccountMenu.css'

/**
 * Nút tài khoản ở góc phải menu ngang, cho cả hai vai trò (mục 3.2, T27): hình tròn chữ cái đầu, tên, ▾.
 * Bấm mở họ tên đầy đủ, Đổi mật khẩu, Đăng xuất.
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
        // Nói rõ nút mở menu tài khoản; tên đọc vẫn chứa đúng chữ đang hiện
        aria-label={`Tài khoản ${user.firstName}`}
        onClick={() => {
          setIsOpen((current) => !current)
        }}
      >
        <span className="account-menu-avatar" aria-hidden="true">
          {nameInitial(user.firstName)}
        </span>
        <span className="account-menu-name">{user.firstName}</span>
        <span className="account-menu-arrow" aria-hidden="true">
          ▾
        </span>
      </button>
      <div id={panelId} className="account-menu-panel" hidden={!isOpen}>
        <SignedInAs className="account-menu-user" />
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
