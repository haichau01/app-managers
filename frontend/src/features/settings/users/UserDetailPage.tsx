import { DeleteUserControl } from './DeleteUserControl'
import { PageHeader } from '../../../shared/PageHeader'
import { Link } from 'react-router'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { canDeleteUsedItems, canResetPasswordOf } from '../../auth/userRole'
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
      <PageHeader title={title} back={{ to: '..', label: 'Người dùng' }} />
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
      <Link className="button-primary full-width" to="edit">
        Sửa
      </Link>
      {/* T29: không tự khoá, tự đặt lại mật khẩu của mình; ẩn nút, máy chủ vẫn chặn */}
      {isSelf ? (
        <OwnAccountNote />
      ) : (
        // Nút chính Sửa ở đầu, Khoá ở cuối cùng, để khó bấm nhầm (8.3)
        <>
          {canResetPasswordOf(signedInUser.role, user.role) ? (
            <Link className="button full-width" to="reset-password">
              Đặt lại mật khẩu
            </Link>
          ) : (
            <OwnerPasswordNote />
          )}
          <LockControl
            user={user}
            lock={() => usersApi.lock(user.id)}
            unlock={() => usersApi.unlock(user.id)}
            refresh={refreshUsers}
            onNotice={setNotice}
          />
          {canDeleteUsedItems(signedInUser.role) && (
            <DeleteUserControl
              userId={user.id}
              username={user.username}
              fullName={user.fullName}
              nextPath="/settings/users"
              trashPlace="Thêm → Thùng rác"
            />
          )}
        </>
      )}
    </div>
  )
}
