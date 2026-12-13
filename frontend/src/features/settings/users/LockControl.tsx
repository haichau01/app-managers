import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState, type RefObject } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import type { UserStatus } from './usersApi'

interface LockControlProps {
  user: { readonly fullName: string; readonly status: UserStatus }
  lock: () => Promise<void>
  unlock: () => Promise<void>
  /** Tải lại dữ liệu đang hiện sau khi khoá, mở khoá. */
  refresh: () => Promise<void>
  onNotice: (notice: string) => void
}

/** Khoá hỏi xác nhận vì người đó bị đăng xuất ngay (F37); mở khoá không cần hỏi. */
export function LockControl({ user, lock, unlock, refresh, onNotice }: LockControlProps) {
  const isOnline = useOnlineStatus()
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
    mutationFn: (action: 'lock' | 'unlock') => (action === 'lock' ? lock() : unlock()),
    onSuccess: async (_, action) => {
      returnFocusToAction.current = true
      onNotice(action === 'lock' ? 'Đã khoá tài khoản.' : 'Đã mở khoá tài khoản.')
      // Tải lại trước rồi mới đóng khung xác nhận: nút Mở khoá đã ở đúng chỗ khi nhận focus
      await refresh()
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
          disabled={change.isPending || !isOnline}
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
          isOnline={isOnline}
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
      <OfflineSaveNote isOnline={isOnline} />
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
  isOnline: boolean
  onAsk: () => void
  onCancel: () => void
  onConfirm: () => void
}

function LockButtonWithConfirm({
  fullName,
  lockButtonRef,
  isConfirming,
  isPending,
  isOnline,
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
        disabled={!isOnline}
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
      isOnline={isOnline}
      onCancel={onCancel}
      onConfirm={onConfirm}
    />
  )
}

interface LockConfirmPanelProps {
  fullName: string
  isPending: boolean
  isOnline: boolean
  onCancel: () => void
  onConfirm: () => void
}

function LockConfirmPanel({
  fullName,
  isPending,
  isOnline,
  onCancel,
  onConfirm,
}: LockConfirmPanelProps) {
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
          disabled={isPending || !isOnline}
          onClick={onConfirm}
        >
          {isPending ? 'Đang khoá…' : 'Khoá tài khoản'}
        </button>
      </div>
    </section>
  )
}
