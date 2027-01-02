import { useState } from 'react'
import { Link } from 'react-router'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { nameInitial } from '../../auth/nameInitial'
import { LockControl } from '../../settings/users/LockControl'
import { roleLabels, statusLabels } from '../../settings/users/userLabels'
import { rentalApi, type PropertyManager } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { SectionHeading } from '../RentalSections'
import { StatusTag } from '../StatusTag'
import { useManagers, useProperties, useRefreshRental } from '../useRental'
import { noPropertyLabel } from './noPropertyLabel'
import { UnassignControl } from './UnassignControl'
import '../../settings/users/users.css'

/** PM14, mục Quản lý khu (PF13): người được giao khu, gồm quản lý khu và chủ tiệm. */
export function ManagersPage() {
  const query = useManagers()
  const properties = useProperties().data ?? []
  const isDesktop = useIsDesktop()
  const [notice, setNotice] = useNoticeFromPreviousPage()
  const assignOwnerLink = (
    <Link className="button" to={rentalPaths.assignOwner}>
      Giao nhà trọ cho chủ tiệm
    </Link>
  )
  const newManagerLink = (
    <Link className="button-primary sticky-action" to={rentalPaths.newManager}>
      + Thêm quản lý nhà trọ
    </Link>
  )
  const maintainedIds = new Set(
    properties
      .filter((property) => property.underMaintenanceSince !== null)
      .map((property) => property.id),
  )

  return (
    <div className="rental-section">
      <SectionHeading
        title="Quản lý nhà trọ"
        note="Mỗi người quản lý đúng một nhà trọ, toàn quyền ở đó."
        action={
          isDesktop && (
            <div className="rental-heading-actions">
              {assignOwnerLink}
              {newManagerLink}
            </div>
          )
        }
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (managers) => managers.length === 0)}
        emptyMessage="Chưa giao nhà trọ cho ai"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(managers) =>
          isDesktop ? (
            <ManagerTable managers={managers} maintainedIds={maintainedIds} onNotice={setNotice} />
          ) : (
            <ManagerCards managers={managers} maintainedIds={maintainedIds} />
          )
        }
      </ScreenStateView>
      {!isDesktop && (
        <>
          {assignOwnerLink}
          {newManagerLink}
        </>
      )}
    </div>
  )
}

interface ManagerListProps {
  managers: readonly PropertyManager[]
  /** Các khu đang bảo trì. */
  maintainedIds: ReadonlySet<number>
}

function ManagerCards({ managers, maintainedIds }: ManagerListProps) {
  return (
    <>
      <ul className="rental-cards">
        {managers.map((manager) => (
          <li key={manager.userId}>
            <Link className="rental-card manager-card" to={rentalPaths.manager(manager.userId)}>
              <span className="manager-avatar" aria-hidden="true">
                {nameInitial(manager.firstName)}
              </span>
              <span className="rental-row-text">
                <strong>{manager.fullName}</strong>
                <span className="note">
                  {manager.username} · {manager.propertyName ?? noPropertyLabel}
                  {manager.role !== 'PROPERTY_MANAGER' && ` · ${roleLabels[manager.role]}`}
                  {manager.status === 'LOCKED' && (
                    <>
                      {' '}
                      · <strong>{statusLabels.LOCKED}</strong>
                    </>
                  )}
                  {manager.propertyId !== null && maintainedIds.has(manager.propertyId) && (
                    <>
                      {' '}
                      · <strong className="rental-warning-text">nhà trọ đang bảo trì</strong>
                    </>
                  )}
                </span>
              </span>
              <span className="rental-chevron" aria-hidden="true">
                ⋮
              </span>
            </Link>
          </li>
        ))}
      </ul>
      <p className="note">
        Chạm một người để Sửa, Đặt lại mật khẩu, Khoá hoặc Mở khoá. Mỗi người quản lý đúng một nhà
        trọ.
      </p>
    </>
  )
}

interface ManagerTableProps extends ManagerListProps {
  onNotice: (notice: string) => void
}

function ManagerTable({ managers, maintainedIds, onNotice }: ManagerTableProps) {
  return (
    <>
      <div className="rental-table-frame">
        <table className="rental-table">
          <thead>
            <tr>
              <th scope="col">Họ tên</th>
              <th scope="col">Nhà trọ</th>
              <th scope="col">Trạng thái</th>
              <th scope="col" className="rental-number-cell">
                Việc
              </th>
            </tr>
          </thead>
          <tbody>
            {managers.map((manager) => (
              <tr key={manager.userId}>
                <th scope="row">
                  <Link className="rental-table-link" to={rentalPaths.manager(manager.userId)}>
                    {manager.fullName}
                  </Link>
                  <p className="note">
                    {manager.username}
                    {manager.role !== 'PROPERTY_MANAGER' && ` · ${roleLabels[manager.role]}`}
                  </p>
                </th>
                <td className="rental-place-cell">{manager.propertyName ?? noPropertyLabel}</td>
                <td>
                  <ManagerTag
                    manager={manager}
                    isPropertyMaintained={
                      manager.propertyId !== null && maintainedIds.has(manager.propertyId)
                    }
                  />
                </td>
                <td>
                  <ManagerActions manager={manager} onNotice={onNotice} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <p className="note">
        Bấm tên để khoá tài khoản. Khoá hoặc đổi nhà trọ của quản lý nhà trọ thì người đó bị đăng
        xuất khỏi mọi máy. Chủ tiệm được giao nhà trọ thấy cả rửa xe và nhà trọ đó; thu ngân không
        được giao nhà trọ. Mật khẩu chủ tiệm đổi ở trang rửa xe.
      </p>
    </>
  )
}

function ManagerTag({
  manager,
  isPropertyMaintained,
}: {
  manager: PropertyManager
  isPropertyMaintained: boolean
}) {
  if (manager.status === 'LOCKED') {
    return <StatusTag tone="idle">{statusLabels.LOCKED}</StatusTag>
  }
  if (isPropertyMaintained) {
    return <StatusTag tone="warn">Nhà trọ đang bảo trì</StatusTag>
  }
  return manager.role === 'PROPERTY_MANAGER' ? (
    <StatusTag tone="ok">{statusLabels.ACTIVE}</StatusTag>
  ) : (
    <StatusTag tone="info">Thấy cả rửa xe</StatusTag>
  )
}

function ManagerActions({
  manager,
  onNotice,
}: {
  manager: PropertyManager
  onNotice: (notice: string) => void
}) {
  const refresh = useRefreshRental()
  // Trạng thái lúc mở bảng: mở khoá xong thì ô này vẫn giữ nút để báo kết quả, không đổi ngay dưới tay người bấm
  const [wasLocked] = useState(manager.status === 'LOCKED')
  const managerPath = rentalPaths.manager(manager.userId)

  if (manager.role !== 'PROPERTY_MANAGER') {
    return (
      <div className="rental-table-actions">
        {/* Chủ tiệm đã bị đổi thành thu ngân thì chỉ còn bỏ giao khu */}
        {manager.role !== 'CASHIER' && (
          <Link className="button" to={`${managerPath}/edit`}>
            Đổi nhà trọ
          </Link>
        )}
        <UnassignControl owner={manager} />
      </div>
    )
  }
  if (manager.propertyId === null) {
    return (
      <div className="rental-table-actions">
        <Link className="button" to={`${managerPath}/edit`}>
          Giao nhà trọ
        </Link>
      </div>
    )
  }
  if (wasLocked) {
    return (
      <div className="rental-table-actions">
        <LockControl
          user={manager}
          lock={() => rentalApi.lockManager(manager.userId)}
          unlock={() => rentalApi.unlockManager(manager.userId)}
          refresh={refresh}
          onNotice={onNotice}
        />
      </div>
    )
  }
  return (
    <div className="rental-table-actions">
      <Link className="button" to={`${managerPath}/edit`}>
        Sửa
      </Link>
      <Link className="button" to={`${managerPath}/reset-password`}>
        Đặt lại mật khẩu
      </Link>
    </div>
  )
}
