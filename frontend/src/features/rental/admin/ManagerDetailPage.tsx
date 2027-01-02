import { DeleteUserControl } from '../../settings/users/DeleteUserControl'
import { rentalPaths } from '../rentalPaths'
import { Link } from 'react-router'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { LockControl } from '../../settings/users/LockControl'
import { roleLabels, statusLabels } from '../../settings/users/userLabels'
import { rentalApi, type PropertyManager } from '../rentalApi'
import { useRefreshRental } from '../useRental'
import { ManagerScreen } from './ManagerScreen'
import { noPropertyLabel } from './noPropertyLabel'
import { UnassignControl } from './UnassignControl'
import '../../settings/users/users.css'

/** PM14: một người được giao khu (PF13). Tài khoản chủ tiệm sửa ở trang quản trị rửa xe, ở đây chỉ giao khu. */
export function ManagerDetailPage() {
  return <ManagerScreen>{(manager) => <ManagerDetail manager={manager} />}</ManagerScreen>
}

function editLabel(manager: PropertyManager): string {
  if (manager.propertyId === null) {
    return 'Giao nhà trọ'
  }
  return manager.role === 'PROPERTY_MANAGER' ? 'Sửa' : 'Đổi nhà trọ'
}

function ManagerDetail({ manager }: { manager: PropertyManager }) {
  const refresh = useRefreshRental()
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="rental-page rental-panel rental-form">
      <dl className="user-facts">
        <dt>Tên đăng nhập</dt>
        <dd>{manager.username}</dd>
        <dt>Vai trò</dt>
        <dd>{roleLabels[manager.role]}</dd>
        <dt>Nhà trọ</dt>
        <dd>{manager.propertyName ?? noPropertyLabel}</dd>
        <dt>Trạng thái</dt>
        <dd>{statusLabels[manager.status]}</dd>
      </dl>
      <p className="form-success" role="status">
        {notice}
      </p>
      {/* Chủ tiệm đã bị đổi thành thu ngân thì chỉ còn bỏ giao khu */}
      {manager.role !== 'CASHIER' && (
        <Link className="button-primary full-width" to="edit">
          {editLabel(manager)}
        </Link>
      )}
      {/* Việc khác về tài khoản ghi nhật ký theo nhà trọ, nên phải giao nhà trọ trước */}
      {manager.propertyId === null ? null : manager.role === 'PROPERTY_MANAGER' ? (
        <>
          <Link className="button full-width" to="reset-password">
            Đặt lại mật khẩu
          </Link>
          <LockControl
            user={manager}
            lock={() => rentalApi.lockManager(manager.userId)}
            unlock={() => rentalApi.unlockManager(manager.userId)}
            refresh={refresh}
            onNotice={setNotice}
          />
        </>
      ) : (
        <UnassignControl owner={manager} />
      )}
      {/* Tài khoản chủ tiệm xoá ở trang quản trị rửa xe */}
      {manager.role === 'PROPERTY_MANAGER' && (
        <DeleteUserControl
          userId={manager.userId}
          username={manager.username}
          fullName={manager.fullName}
          nextPath={rentalPaths.managers}
          trashPlace="Tất cả nhà trọ → Thùng rác"
        />
      )}
    </div>
  )
}
