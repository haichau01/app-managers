import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { Link } from 'react-router'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { canResetPasswordOf } from '../../auth/userRole'
import { LockControl } from './LockControl'
import { OwnAccountNote } from './OwnAccountNote'
import { OwnerPasswordNote } from './OwnerPasswordNote'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { roleLabels, statusLabels } from './userLabels'
import { usersApi, type UserSummary } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'
import { useRefreshUsers } from './useUsers'

/** M20: một người dùng; Sửa, Khoá/Mở khoá, Đặt lại mật khẩu (F37). */
export function UserDetailPage() {
  const { state, retry } = useUserFromRoute()
  // Tiêu đề có họ tên để trình đọc màn hình và tên tab nói đang xem ai
  const title = state.kind === 'ready' ? state.data.fullName : undefined

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Người dùng" title={title} />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {(user) => <UserDetail user={user} />}
      </ScreenStateView>
    </>
  )
}

function UserDetail({ user }: { user: UserSummary }) {
  const refreshUsers = useRefreshUsers()
  const { user: signedInUser } = useSession()
  const isSelf = signedInUser.userId === user.id
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="user-detail">
      <dl className="user-facts">
        <dt>Họ tên</dt>
        <dd>{user.fullName}</dd>
        <dt>Tên đăng nhập</dt>
        <dd>{user.username}</dd>
        <dt>Vai trò</dt>
        <dd>{roleLabels[user.role]}</dd>
        <dt>Trạng thái</dt>
        <dd>{statusLabels[user.status]}</dd>
      </dl>
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      {/* T29: không tự khoá, tự đặt lại mật khẩu của mình; ẩn nút, máy chủ vẫn chặn */}
      {isSelf ? (
        <OwnAccountNote />
      ) : (
        // Khoá xa nút chính Sửa ở cuối trang, để khó bấm nhầm
        <>
          <LockControl
            user={user}
            lock={() => usersApi.lock(user.id)}
            unlock={() => usersApi.unlock(user.id)}
            refresh={refreshUsers}
            onNotice={setNotice}
          />
          {canResetPasswordOf(signedInUser.role, user.role) ? (
            <Link className="button full-width" to="reset-password">
              Đặt lại mật khẩu
            </Link>
          ) : (
            <OwnerPasswordNote />
          )}
        </>
      )}
      <Link className="button-primary full-width sticky-action" to="edit">
        Sửa
      </Link>
    </div>
  )
}
