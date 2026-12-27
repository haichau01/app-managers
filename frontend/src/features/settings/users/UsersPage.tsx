import { Link } from 'react-router'
import { PageHeader } from '../../../shared/PageHeader'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { nameInitial } from '../../auth/nameInitial'
import { useSession } from '../../auth/session'
import { UserActions } from './UserActions'
import { roleLabels, statusLabels } from './userLabels'
import type { UserSummary } from './usersApi'
import { useUsers } from './useUsers'
import './users.css'

/**
 * M20, mục Người dùng: họ tên, vai trò; nhãn trạng thái chỉ hiện khi Đã khoá (sửa ở 1.40). Bấm một người để mở trang của
 * người đó; máy tính có thêm nút ⋯ làm ngay tại danh sách.
 */
export function UsersPage() {
  const query = useUsers()
  const isDesktop = useIsDesktop()
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="users-page list-page">
      <PageHeader title="Người dùng" back={{ to: '..', label: 'Cài đặt' }} />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (users) => users.length === 0)}
        emptyMessage="Chưa có người dùng"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(users) => (
          <ul className="user-list card-rows">
            {users.map((user) => (
              <li key={user.id} className="user-row">
                <UserLink user={user} />
                {isDesktop && <UserActions user={user} onNotice={setNotice} />}
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      {/* Nút chính cuối danh sách, cố định dưới màn trên điện thoại; máy tính nằm cạnh tiêu đề (8.3) */}
      <Link className="button-primary full-width sticky-action list-page-action" to="new">
        Thêm người dùng
      </Link>
    </div>
  )
}

function UserLink({ user }: { user: UserSummary }) {
  const { user: signedInUser } = useSession()
  return (
    <Link className="user-card" to={String(user.id)}>
      <span className="user-avatar" aria-hidden="true" data-locked={user.status === 'LOCKED'}>
        {nameInitial(user.fullName.split(' ').at(-1) ?? '')}
      </span>
      <span className="user-card-text">
        <span className="user-card-title">
          <span className="user-card-name">{user.fullName}</span>
          {user.id === signedInUser.userId && (
            <span className="status-chip status-chip-primary">Bạn</span>
          )}
          {user.status === 'LOCKED' && (
            <span className="status-chip status-chip-danger">{statusLabels[user.status]}</span>
          )}
        </span>
        <span className="note">
          {user.username} · {roleLabels[user.role]}
        </span>
      </span>
    </Link>
  )
}
