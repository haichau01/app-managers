import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useLocation } from 'react-router'
import { PageHeading } from '../../../shared/PageHeading'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { roleLabels, statusLabels } from './userLabels'
import { usersApi, type UserSummary } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'
import { useRefreshUsers } from './useUsers'

/** M20: một người dùng; Sửa, Khoá/Mở khoá, Đặt lại mật khẩu (F37). */
export function UserDetailPage() {
  const { state, retry } = useUserFromRoute()

  return (
    <>
      <PageHeading title="Người dùng" />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {(user) => <UserDetail user={user} />}
      </ScreenStateView>
    </>
  )
}

function UserDetail({ user }: { user: UserSummary }) {
  const isSelf = useSession().user.userId === user.id
  const location = useLocation()
  const noticeFromPreviousPage = readNotice(location.state)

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
      {noticeFromPreviousPage && (
        <p className="form-success" role="status">
          {noticeFromPreviousPage}
        </p>
      )}
      <Link className="button-primary full-width" to="edit">
        Sửa
      </Link>
      {/* T29: không tự khoá, tự đặt lại mật khẩu của mình; ẩn nút, máy chủ vẫn chặn */}
      {isSelf ? (
        <p className="note">Đây là tài khoản của bạn. Đổi mật khẩu của mình ở mục Đổi mật khẩu.</p>
      ) : (
        <>
          <Link className="button full-width" to="reset-password">
            Đặt lại mật khẩu
          </Link>
          <LockControl user={user} />
        </>
      )}
    </div>
  )
}

/** Khoá hỏi xác nhận vì người đó bị đăng xuất ngay (F37); mở khoá không cần hỏi. */
function LockControl({ user }: { user: UserSummary }) {
  const refreshUsers = useRefreshUsers()
  const [isConfirming, setIsConfirming] = useState(false)
  const [notice, setNotice] = useState('')

  const change = useMutation({
    mutationFn: (action: 'lock' | 'unlock') =>
      action === 'lock' ? usersApi.lock(user.id) : usersApi.unlock(user.id),
    onSuccess: async (_, action) => {
      setIsConfirming(false)
      setNotice(action === 'lock' ? 'Đã khoá tài khoản.' : 'Đã mở khoá tài khoản.')
      await refreshUsers()
    },
  })

  const error = change.isError ? errorMessageOf(change.error) : ''

  return (
    <div className="lock-control">
      {user.status === 'LOCKED' ? (
        <button
          type="button"
          className="button full-width"
          disabled={change.isPending}
          onClick={() => {
            change.mutate('unlock')
          }}
        >
          {change.isPending ? 'Đang mở khoá…' : 'Mở khoá'}
        </button>
      ) : (
        <LockButtonWithConfirm
          fullName={user.fullName}
          isConfirming={isConfirming}
          isPending={change.isPending}
          onAsk={() => {
            setNotice('')
            change.reset()
            setIsConfirming(true)
          }}
          onCancel={() => {
            setIsConfirming(false)
          }}
          onConfirm={() => {
            change.mutate('lock')
          }}
        />
      )}
      <p className="form-error" role="alert">
        {error}
      </p>
      <p className="form-success" role="status">
        {notice}
      </p>
    </div>
  )
}

interface LockButtonWithConfirmProps {
  fullName: string
  isConfirming: boolean
  isPending: boolean
  onAsk: () => void
  onCancel: () => void
  onConfirm: () => void
}

function LockButtonWithConfirm({
  fullName,
  isConfirming,
  isPending,
  onAsk,
  onCancel,
  onConfirm,
}: LockButtonWithConfirmProps) {
  if (!isConfirming) {
    return (
      <button type="button" className="button button-danger full-width" onClick={onAsk}>
        Khoá
      </button>
    )
  }

  return (
    <section className="confirm-panel" aria-label="Xác nhận khoá">
      <p>
        Khoá tài khoản của <strong>{fullName}</strong>? Người này bị đăng xuất ngay và không đăng
        nhập được cho đến khi mở khoá.
      </p>
      <div className="confirm-actions">
        <button type="button" className="button" disabled={isPending} onClick={onCancel}>
          Huỷ
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={isPending}
          onClick={onConfirm}
        >
          {isPending ? 'Đang khoá…' : 'Khoá tài khoản'}
        </button>
      </div>
    </section>
  )
}

function readNotice(state: unknown): string | undefined {
  if (typeof state !== 'object' || state === null || !('notice' in state)) {
    return undefined
  }
  return typeof state.notice === 'string' ? state.notice : undefined
}
