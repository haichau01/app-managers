import { useState, type ReactNode } from 'react'
import { errorMessageOf } from '../api/errorMessages'
import { showFieldErrorsInForm } from '../form/showFieldErrorsInForm'
import { Sheet } from './Sheet'
import { OfflineSaveNote } from '../network/OfflineSaveNote'
import { useOnlineStatus } from '../network/useOnlineStatus'

// CancelReasons.MaxLength ở máy chủ: lý do huỷ phiếu 1–200 ký tự (9.3, ly_do_huy)
const maxReasonLength = 200

interface CancelReasonSheetProps {
  title: string
  /** Từ trên nút và ô lý do. */
  verb?: 'huỷ' | 'xoá'
  /** Huỷ thì điều gì xảy ra, để người dùng biết trước khi xác nhận. */
  children: ReactNode
  isPending: boolean
  error: Error | null
  onConfirm: (reason: string) => void
  onClose: () => void
}

/** Bảng huỷ phiếu kèm lý do bắt buộc (phiếu quỹ M14, phiếu thu nợ M22). Hoá đơn có bảng riêng ở M09. */
export function CancelReasonSheet({
  title,
  verb = 'huỷ',
  children,
  isPending,
  error,
  onConfirm,
  onClose,
}: CancelReasonSheetProps) {
  const [reason, setReason] = useState('')
  const isOnline = useOnlineStatus()
  const [reasonError, setReasonError] = useState('')
  // Đang gửi thì không đóng: đóng rồi máy chủ báo lỗi thì không ai thấy câu lỗi
  const closeUnlessSending = () => {
    if (!isPending) {
      onClose()
    }
  }

  return (
    <Sheet title={title} onClose={closeUnlessSending}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = reason.trim()
          if (trimmed === '') {
            showFieldErrorsInForm(event.currentTarget, () => {
              setReasonError(`Nhập lý do ${verb}`)
            })
            return
          }
          setReasonError('')
          onConfirm(trimmed)
        }}
      >
        {children}
        <div className="field">
          <label className="field-label" htmlFor="cancel-reason">
            Lý do {verb}{' '}
            <span className="required-mark" aria-hidden="true">
              *
            </span>
          </label>
          <input
            id="cancel-reason"
            className="text-input"
            type="text"
            maxLength={maxReasonLength}
            value={reason}
            aria-required="true"
            aria-invalid={reasonError !== ''}
            aria-describedby={reasonError === '' ? undefined : 'cancel-reason-error'}
            onChange={(event) => {
              setReason(event.target.value)
            }}
          />
          {reasonError && (
            <p id="cancel-reason-error" className="field-error">
              {reasonError}
            </p>
          )}
        </div>
        {error && (
          <p className="form-error" role="alert">
            {errorMessageOf(error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <div className="sheet-actions">
          <button type="button" className="button" disabled={isPending} onClick={onClose}>
            Ở lại
          </button>
          <button type="submit" className="button button-danger" disabled={!isOnline || isPending}>
            {isPending ? `Đang ${verb}...` : `Xác nhận ${verb}`}
          </button>
        </div>
      </form>
    </Sheet>
  )
}
