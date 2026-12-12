import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmPanel } from '../../../shared/ConfirmPanel'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import {
  useNoticeFromPreviousPage,
  type NoticeState,
} from '../../../shared/useNoticeFromPreviousPage'
import { LockControl } from '../../settings/users/LockControl'
import { roleLabels, statusLabels } from '../../settings/users/userLabels'
import { rentalApi, type PropertyManager } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'
import { ManagerScreen } from './ManagerScreen'
import '../../settings/users/users.css'

/** PM14: một người được giao khu (PF13). Tài khoản chủ tiệm sửa ở trang quản trị rửa xe, ở đây chỉ giao khu. */
export function ManagerDetailPage() {
  return <ManagerScreen>{(manager) => <ManagerDetail manager={manager} />}</ManagerScreen>
}

function ManagerDetail({ manager }: { manager: PropertyManager }) {
  const refresh = useRefreshRental()
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="user-detail">
      <dl className="user-facts">
        <dt>Tên đăng nhập</dt>
        <dd>{manager.username}</dd>
        <dt>Vai trò</dt>
        <dd>{roleLabels[manager.role]}</dd>
        <dt>Khu</dt>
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
        <Link className="button-primary full-width sticky-action" to="edit">
          {manager.role === 'PROPERTY_MANAGER' ? 'Sửa' : 'Đổi khu'}
        </Link>
      )}
    </div>
  )
}

function UnassignControl({ owner }: { owner: PropertyManager }) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [isConfirming, setIsConfirming] = useState(false)
  const unassign = useMutation({
    mutationFn: () => rentalApi.unassignOwner(owner.userId),
    onSuccess: async () => {
      // Về danh sách trước rồi mới tải lại: tải lại trước thì trang này nháy câu "Không tìm thấy người này"
      await navigate(rentalPaths.managers, {
        state: { notice: `Đã bỏ giao khu cho ${owner.fullName}.` } satisfies NoticeState,
      })
      await refresh()
    },
  })

  if (!isConfirming) {
    return (
      <button
        type="button"
        className="button button-danger full-width"
        onClick={() => {
          setIsConfirming(true)
        }}
      >
        Bỏ giao khu
      </button>
    )
  }

  return (
    <ConfirmPanel
      label="Xác nhận bỏ giao khu"
      question={
        <>
          Bỏ giao {owner.propertyName} cho <strong>{owner.fullName}</strong>? Người này không vào
          được phòng trọ nữa; phần rửa xe không đổi.
        </>
      }
    >
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          disabled={unassign.isPending}
          onClick={() => {
            setIsConfirming(false)
          }}
        >
          Giữ nguyên
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={unassign.isPending || !isOnline}
          onClick={() => {
            unassign.mutate()
          }}
        >
          {unassign.isPending ? 'Đang lưu...' : 'Xác nhận bỏ giao'}
        </button>
      </div>
      <p className="form-error" role="alert">
        {unassign.error && errorMessageOf(unassign.error)}
      </p>
    </ConfirmPanel>
  )
}
