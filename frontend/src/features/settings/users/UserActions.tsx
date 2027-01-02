import { Link } from 'react-router'
import { useDropdown } from '../../../shared/useDropdown'
import { useSession } from '../../auth/session'
import { canDeleteUsedItems, canResetPasswordOf } from '../../auth/userRole'
import { LockControl } from './LockControl'
import { usersApi, type UserSummary } from './usersApi'
import { useRefreshUsers } from './useUsers'

interface UserActionsProps {
  user: UserSummary
  onNotice: (notice: string) => void
}

/**
 * Máy tính: Sửa, Đặt lại mật khẩu, Khoá trong nút ⋯; người đang khoá có sẵn nút Mở khoá (M20, sửa ở 1.40).
 * Chính mình chỉ có Sửa: không tự khoá, tự đặt lại mật khẩu (T29).
 */
export function UserActions({ user, onNotice }: UserActionsProps) {
  const { user: signedInUser } = useSession()
  const refreshUsers = useRefreshUsers()
  const { close, containerProps, toggleProps, panelProps } = useDropdown()
  const userPath = String(user.id)

  if (signedInUser.userId === user.id) {
    return (
      <Link className="button user-row-edit" to={`${userPath}/edit`}>
        Sửa
      </Link>
    )
  }

  const lockControl = (
    <LockControl
      user={user}
      lock={() => usersApi.lock(user.id)}
      unlock={() => usersApi.unlock(user.id)}
      refresh={refreshUsers}
      onNotice={onNotice}
    />
  )
  const isLocked = user.status === 'LOCKED'

  return (
    <>
      {isLocked && lockControl}
      <div className="user-menu" {...containerProps}>
        <button
          {...toggleProps}
          className="icon-button-plain"
          aria-label={`Việc với ${user.fullName}`}
        >
          <span aria-hidden="true">⋯</span>
        </button>
        <div {...panelProps} className="user-menu-panel">
          <Link className="user-menu-item" to={`${userPath}/edit`} onClick={close}>
            Sửa họ tên, vai trò
          </Link>
          {canResetPasswordOf(signedInUser.role, user.role) && (
            <Link className="user-menu-item" to={`${userPath}/reset-password`} onClick={close}>
              Đặt lại mật khẩu
            </Link>
          )}
          {canDeleteUsedItems(signedInUser.role) && (
            <Link className="user-menu-item" to={userPath} onClick={close}>
              Xem, xoá tài khoản
            </Link>
          )}
          {/* Khoá hỏi xác nhận ngay trong khung này */}
          {!isLocked && lockControl}
        </div>
      </div>
    </>
  )
}
