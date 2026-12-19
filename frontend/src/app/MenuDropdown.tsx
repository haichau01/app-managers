import type { ReactNode } from 'react'
import { Link, matchPath, useLocation } from 'react-router'
import type { MenuItem } from './menus'
import { homePath } from '../shared/homePath'
import { useDropdown } from '../shared/useDropdown'

interface MenuDropdownProps {
  /** Chữ và biểu tượng trên nút, trước dấu ▾. */
  readonly label: ReactNode
  /** Tên đọc của nút khi chữ trên nút chưa đủ ý, ví dụ nút chuyển phần. */
  readonly accessibleName?: string
  readonly items: readonly MenuItem[]
  readonly className?: string
}

/** Nút trên menu ngang mở danh sách trang (Thêm ▾, Rửa xe ▾; mục 3.2, sửa ở 1.39). */
export function MenuDropdown({ label, accessibleName, items, className }: MenuDropdownProps) {
  const { close, containerProps, toggleProps, panelProps } = useDropdown()
  const { pathname } = useLocation()
  // Đang ở một trang trong danh sách thì nút sáng như mục menu đang mở
  const currentItem = items.find((item) =>
    // Trang chủ "/" là đầu của mọi đường dẫn nên chỉ so đúng chính nó
    matchPath({ path: item.path, end: item.path === homePath }, pathname),
  )

  return (
    <div className={`menu-dropdown ${className ?? ''}`} {...containerProps}>
      <button
        {...toggleProps}
        className={
          currentItem ? 'menu-link menu-dropdown-toggle active' : 'menu-link menu-dropdown-toggle'
        }
        aria-label={accessibleName}
      >
        {label}
        {/* Dấu cách để tên đọc của nút không dính chữ */}{' '}
        {currentItem && <span className="menu-dropdown-current">· {currentItem.label}</span>}
        <ArrowDownIcon />
      </button>
      <div {...panelProps} className="menu-dropdown-panel">
        {items.map((item) => (
          <Link key={item.path} className="menu-dropdown-item" to={item.path} onClick={close}>
            {item.icon}
            {item.label}
          </Link>
        ))}
      </div>
    </div>
  )
}

function ArrowDownIcon() {
  return (
    <svg
      aria-hidden="true"
      className="menu-dropdown-arrow"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.2"
      strokeLinecap="round"
      strokeLinejoin="round"
    >
      <path d="M6 9l6 6 6-6" />
    </svg>
  )
}
