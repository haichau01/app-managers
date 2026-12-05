import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState, type RefObject } from 'react'
import { Link } from 'react-router'
import { BackLink } from '../../../shared/BackLink'
import { PageHeading } from '../../../shared/PageHeading'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useSession } from '../../auth/session'
import { OwnAccountNote } from './OwnAccountNote'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { roleLabels, statusLabels } from './userLabels'
import { usersApi, type UserSummary } from './usersApi'
import { userNotFoundMessage, useUserFromRoute } from './useUserFromRoute'
import { useRefreshUsers } from './useUsers'

/** M20: một người dùng; Sửa, Khoá/Mở khoá, Đặt lại mật khẩu (F37). */
export function UserDetailPage() {
  const { state, retry } = useUserFromRoute()
  // Tiêu đề có họ tên để trình đọc màn hình và tên tab nói đang xem ai
  const title = state.kind === 'ready' ? `Người dùng: ${state.data.fullName}` : 'Người dùng'

  return (
    <>
      <BackLink to=".." label="Người dùng" />
      <PageHeading title={title} />
      <ScreenStateView state={state} emptyMessage={userNotFoundMessage} onRetry={retry}>
        {(user) => <UserDetail user={user} />}
      </ScreenStateView>
    </>
  )
}

function UserDetail({ user }: { user: UserSummary }) {
  const isSelf = useSession().user.userId === user.id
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
          <LockControl user={user} onNotice={setNotice} />
          <Link className="button full-width" to="reset-password">
            Đặt lại mật khẩu
          </Link>
        </>
      )}
      <Link className="button-primary full-width sticky-action" to="edit">
        Sửa
      </Link>
    </div>
  )
}

/** Khoá hỏi xác nhận vì người đó bị đăng xuất ngay (F37); mở khoá không cần hỏi. */
function LockControl({
  user,
  onNotice,
}: {
  user: UserSummary
  onNotice: (notice: string) => void
}) {
  const refreshUsers = useRefreshUsers()
  const [isConfirming, setIsConfirming] = useState(false)
  const actionButtonRef = useRef<HTMLButtonElement>(null)
  const returnFocusToAction = useRef(false)

  // Huỷ, khoá xong hay mở khoá xong thì nút cũ biến mất; đưa focus về nút đang ở chỗ đó, không để rơi về đầu trang
  useEffect(() => {
    if (!returnFocusToAction.current || isConfirming) {
      return
    }
    returnFocusToAction.current = false
    actionButtonRef.current?.focus()
  }, [isConfirming, user.status])

  const change = useMutation({
    mutationFn: (action: 'lock' | 'unlock') =>
      action === 'lock' ? usersApi.lock(user.id) : usersApi.unlock(user.id),
    onSuccess: async (_, action) => {
      returnFocusToAction.current = true
      onNotice(action === 'lock' ? 'Đã khoá tài khoản.' : 'Đã mở khoá tài khoản.')
      // Tải lại trước rồi mới đóng khung xác nhận: nút Mở khoá đã ở đúng chỗ khi nhận focus
      await refreshUsers()
      setIsConfirming(false)
    },
  })

  const error = change.isError ? errorMessageOf(change.error) : ''

  return (
    <div className="lock-control">
      {user.status === 'LOCKED' ? (
        <button
          ref={actionButtonRef}
          type="button"
          className="button full-width"
          disabled={change.isPending}
          onClick={() => {
            onNotice('')
            change.mutate('unlock')
          }}
        >
          {change.isPending ? 'Đang mở khoá…' : 'Mở khoá'}
        </button>
      ) : (
        <LockButtonWithConfirm
          fullName={user.fullName}
          lockButtonRef={actionButtonRef}
          isConfirming={isConfirming}
          isPending={change.isPending}
          onAsk={() => {
            onNotice('')
            change.reset()
            setIsConfirming(true)
          }}
          onCancel={() => {
            returnFocusToAction.current = true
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
    </div>
  )
}

interface LockButtonWithConfirmProps {
  fullName: string
  lockButtonRef: RefObject<HTMLButtonElement | null>
  isConfirming: boolean
  isPending: boolean
  onAsk: () => void
  onCancel: () => void
  onConfirm: () => void
}

function LockButtonWithConfirm({
  fullName,
  lockButtonRef,
  isConfirming,
  isPending,
  onAsk,
  onCancel,
  onConfirm,
}: LockButtonWithConfirmProps) {
  if (!isConfirming) {
    return (
      <button
        ref={lockButtonRef}
        type="button"
        className="button button-danger full-width"
        onClick={onAsk}
      >
        Khoá
      </button>
    )
  }

  return (
    <LockConfirmPanel
      fullName={fullName}
      isPending={isPending}
      onCancel={onCancel}
      onConfirm={onConfirm}
    />
  )
}

interface LockConfirmPanelProps {
  fullName: string
  isPending: boolean
  onCancel: () => void
  onConfirm: () => void
}

function LockConfirmPanel({ fullName, isPending, onCancel, onConfirm }: LockConfirmPanelProps) {
  const questionRef = useRef<HTMLParagraphElement>(null)

  // Nút Khoá vừa biến mất: đưa focus vào câu hỏi để trình đọc màn hình đọc đang được hỏi gì
  useEffect(() => {
    questionRef.current?.focus()
  }, [])

  return (
    <section className="confirm-panel" aria-label="Xác nhận khoá">
      <p ref={questionRef} tabIndex={-1}>
        Khoá tài khoản của <strong>{fullName}</strong>? Người này bị đăng xuất ngay và không đăng
        nhập được cho đến khi mở khoá.
      </p>
      <div className="confirm-actions">
        {/* Ghi đúng việc sẽ xảy ra (8.7); "Huỷ" trong app còn nghĩa là huỷ hoá đơn, huỷ phiếu */}
        <button type="button" className="button" disabled={isPending} onClick={onCancel}>
          Không khoá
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
