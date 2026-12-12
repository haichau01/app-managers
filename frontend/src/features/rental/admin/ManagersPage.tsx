import { Link } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { roleLabels, statusLabels } from '../../settings/users/userLabels'
import type { UserStatus } from '../../settings/users/usersApi'
import { rentalPaths } from '../rentalPaths'
import { useManagers } from '../useRental'

const statusTones: Readonly<Record<UserStatus, string>> = { ACTIVE: 'success', LOCKED: 'danger' }

/** PM14, mục Quản lý khu (PF13): người được giao khu, gồm quản lý khu và chủ tiệm. */
export function ManagersPage() {
  const query = useManagers()
  const [notice] = useNoticeFromPreviousPage()

  return (
    <div className="rental-page">
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (managers) => managers.length === 0)}
        emptyMessage="Chưa giao khu cho ai"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(managers) => (
          <ul className="rental-cards">
            {managers.map((manager) => (
              <li key={manager.userId}>
                <Link className="rental-card" to={String(manager.userId)}>
                  <span className="rental-card-header">
                    <span className="rental-card-title">{manager.fullName}</span>
                    <span className={`rental-status rental-status-${statusTones[manager.status]}`}>
                      {statusLabels[manager.status]}
                    </span>
                  </span>
                  <span className="note">
                    {manager.username} · {roleLabels[manager.role]} · {manager.propertyName}
                  </span>
                </Link>
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
      <Link className="button full-width" to={rentalPaths.assignOwner}>
        Giao khu cho chủ tiệm
      </Link>
      <Link className="button-primary full-width sticky-action" to="new">
        Thêm quản lý khu
      </Link>
    </div>
  )
}
