import { Link } from 'react-router'
import { BreadcrumbHeading } from '../../../shared/BreadcrumbHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { roleLabels, statusLabels } from './userLabels'
import { useUsers } from './useUsers'
import './users.css'

/** M20, mục Người dùng: họ tên, vai trò, trạng thái; bấm một người để sửa, khoá, đặt lại mật khẩu. */
export function UsersPage() {
  const query = useUsers()

  return (
    <>
      <BreadcrumbHeading to=".." parentLabel="Cài đặt" title="Người dùng" />
      <ScreenStateView
        state={queryScreenState(query, (users) => users.length === 0)}
        emptyMessage="Chưa có người dùng"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(users) => (
          <ul className="user-list">
            {users.map((user) => (
              <li key={user.id}>
                <Link className="user-card" to={String(user.id)}>
                  <span className="user-card-name">{user.fullName}</span>
                  <span className="note">
                    {user.username} · {roleLabels[user.role]}
                  </span>
                  <span className={`user-status user-status-${user.status.toLowerCase()}`}>
                    {statusLabels[user.status]}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      {/* Nút chính cuối danh sách, cố định dưới màn trên điện thoại (8.3) */}
      <Link className="button-primary full-width sticky-action users-add" to="new">
        Thêm người dùng
      </Link>
    </>
  )
}
