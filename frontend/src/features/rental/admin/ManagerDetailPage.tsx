import { Link } from 'react-router'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { LockControl } from '../../settings/users/LockControl'
import { roleLabels, statusLabels } from '../../settings/users/userLabels'
import { rentalApi, type PropertyManager } from '../rentalApi'
import { useRefreshRental } from '../useRental'
import { ManagerScreen } from './ManagerScreen'
import { UnassignControl } from './UnassignControl'
import '../../settings/users/users.css'

/** PM14: một người được giao khu (PF13). Tài khoản chủ tiệm sửa ở trang quản trị rửa xe, ở đây chỉ giao khu. */
export function ManagerDetailPage() {
  return <ManagerScreen>{(manager) => <ManagerDetail manager={manager} />}</ManagerScreen>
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
        <dd>{manager.propertyName}</dd>
        <dt>Trạng thái</dt>
        <dd>{statusLabels[manager.status]}</dd>
      </dl>
      <p className="form-success" role="status">
        {notice}
      </p>
      {manager.role === 'PROPERTY_MANAGER' ? (
        <>
          <LockControl
            user={manager}
            lock={() => rentalApi.lockManager(manager.userId)}
            unlock={() => rentalApi.unlockManager(manager.userId)}
            refresh={refresh}
            onNotice={setNotice}
          />
          <Link className="button full-width" to="reset-password">
            Đặt lại mật khẩu
          </Link>
        </>
      ) : (
        <UnassignControl owner={manager} />
      )}
      {/* Chủ tiệm đã bị đổi thành thu ngân thì chỉ còn bỏ giao khu */}
      {manager.role !== 'CASHIER' && (
        <Link className="button-primary full-width" to="edit">
          {manager.role === 'PROPERTY_MANAGER' ? 'Sửa' : 'Đổi nhà trọ'}
        </Link>
      )}
    </div>
  )
}
