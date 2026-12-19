import { Link } from 'react-router'
import { LogoutButton } from '../features/auth/LogoutButton'
import { nameInitial } from '../features/auth/nameInitial'
import { useSession } from '../features/auth/session'
import { SignedInAs } from '../features/auth/SignedInAs'
import { roleLabels } from '../features/settings/users/userLabels'
import type { MenuItem } from './menus'
import { appPages } from './pages'
import { useDropdown } from '../shared/useDropdown'
import { useBackupMenuItem } from './useBackupMenuItem'
import './AccountMenu.css'

/**
 * Nút tài khoản ở góc phải menu ngang, cho cả hai vai trò (mục 3.2, T27): hình tròn chữ cái đầu, tên, ▾.
 * Bấm mở họ tên đầy đủ, vai trò, Cài đặt (chủ tiệm), Đổi mật khẩu, Đăng xuất (sửa ở 1.28).
 * @param settings Trang quản trị của khung đang mở; bỏ trống khi người này không có.
 * @param subtitle Dòng nhỏ dưới tên trên nút; phòng trọ hiện vai trò ở đây (17.7).
 */
export function AccountMenu({ settings, subtitle }: { settings?: MenuItem; subtitle?: string }) {
  const { user } = useSession()
  const backupItem = useBackupMenuItem()
  const { close, containerProps, toggleProps, panelProps } = useDropdown()

  return (
    <div className="account-menu" {...containerProps}>
      <button
        {...toggleProps}
        className="account-menu-toggle"
        // Nói rõ nút mở menu tài khoản; tên đọc vẫn chứa đúng chữ đang hiện
        aria-label={`Tài khoản ${user.firstName}`}
      >
        <span className="account-menu-avatar" aria-hidden="true">
          {nameInitial(user.firstName)}
        </span>
        <span className="account-menu-name">
          {user.firstName}
          {subtitle && <span className="account-menu-subtitle">{subtitle}</span>}
        </span>
        <span className="account-menu-arrow" aria-hidden="true">
          ▾
        </span>
      </button>
      <div {...panelProps} className="account-menu-panel">
        <div className="account-menu-header">
          <span className="account-menu-avatar account-menu-avatar-large" aria-hidden="true">
            {nameInitial(user.firstName)}
          </span>
          <div className="account-menu-identity">
            <SignedInAs className="account-menu-user" />
            <span className="account-menu-role">{roleLabels[user.role]}</span>
          </div>
        </div>
        <div className="account-menu-items">
          {settings && (
            <AccountMenuLink path={settings.path} label={settings.label} onClose={close} />
          )}
          {backupItem && (
            <AccountMenuLink
              path={backupItem.path}
              label={backupItem.label}
              note={backupItem.note}
              onClose={close}
            />
          )}
          <AccountMenuLink
            path={appPages.changePassword.path}
            label={appPages.changePassword.title}
            onClose={close}
          />
        </div>
        <div className="account-menu-footer">
          <LogoutButton className="account-menu-item account-menu-logout" />
        </div>
      </div>
    </div>
  )
}

function AccountMenuLink({
  path,
  label,
  note,
  onClose,
}: {
  path: string
  label: string
  note?: string
  onClose: () => void
}) {
  return (
    <Link className="account-menu-item" to={path} onClick={onClose}>
      <span>
        {label}
        {note && <span className="account-menu-note">{note}</span>}
      </span>
    </Link>
  )
}
