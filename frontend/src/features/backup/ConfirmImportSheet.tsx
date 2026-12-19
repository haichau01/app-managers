import { useState } from 'react'
import { RequiredField } from '../../shared/form/RequiredField'
import { showFieldErrorsInForm } from '../../shared/form/showFieldErrorsInForm'
import { formatDateTime } from '../../shared/format/dateTime'
import { useOnlineStatus } from '../../shared/network/useOnlineStatus'
import { Sheet } from '../../shared/sheet/Sheet'

interface ConfirmImportSheetProps {
  /** Phần sẽ nạp, viết thường: "rửa xe", "cả hai phần". */
  chosenLabel: string
  shopName: string
  fileCreatedAt: string
  isPending: boolean
  /** Mất kết nối giữa lúc nạp, đang hỏi lại máy chủ. */
  isCheckingResult: boolean
  error: string | null
  onConfirm: () => void
  onClose: () => void
}

/** Gõ lại tên tiệm rồi mới nạp (mục 4.11 bước 3), để không nạp nhầm hệ thống. */
export function ConfirmImportSheet({
  chosenLabel,
  shopName,
  fileCreatedAt,
  isPending,
  isCheckingResult,
  error,
  onConfirm,
  onClose,
}: ConfirmImportSheetProps) {
  const isOnline = useOnlineStatus()
  const [typedName, setTypedName] = useState('')
  const [nameError, setNameError] = useState<string>()

  return (
    <Sheet title={`Nạp dữ liệu ${chosenLabel}?`} onClose={onClose}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          if (typedName.trim() !== shopName) {
            showFieldErrorsInForm(event.currentTarget, () => {
              setNameError('Tên tiệm gõ lại chưa đúng')
            })
            return
          }
          setNameError(undefined)
          onConfirm()
        }}
      >
        <p>
          Dữ liệu {chosenLabel} sẽ như lúc <strong>{formatDateTime(fileCreatedAt)}</strong>. Trong
          lúc nạp, các máy khác chưa ghi được phần này. Nếu có lỗi, dữ liệu giữ nguyên như hiện tại.
        </p>
        <RequiredField
          id="backup-shop-name"
          label={`Gõ tên tiệm “${shopName}” để xác nhận`}
          error={nameError}
        >
          {(describedBy) => (
            <input
              id="backup-shop-name"
              className="text-input"
              type="text"
              autoComplete="off"
              value={typedName}
              disabled={isPending}
              aria-required="true"
              aria-invalid={nameError !== undefined}
              aria-describedby={describedBy}
              onChange={(event) => {
                setTypedName(event.target.value)
              }}
            />
          )}
        </RequiredField>
        <p className="form-error" role="alert">
          {error}
        </p>
        <p className="note" role="status">
          {progressText(isPending, isCheckingResult)}
        </p>
        {!isOnline && !isPending && <p className="note">Mất mạng: chưa nạp được.</p>}
        <div className="sheet-actions">
          <button type="button" className="button" disabled={isPending} onClick={onClose}>
            Không nạp
          </button>
          <button type="submit" className="button-primary" disabled={isPending || !isOnline}>
            {isPending ? 'Đang nạp…' : `Nạp dữ liệu ${chosenLabel}`}
          </button>
        </div>
      </form>
    </Sheet>
  )
}

function progressText(isPending: boolean, isCheckingResult: boolean): string {
  if (!isPending) {
    return ''
  }
  return isCheckingResult
    ? 'Mất kết nối. Đang kiểm tra kết quả, đừng đóng trang này.'
    : 'Đang gửi file và nạp, có thể mất vài phút. Đừng đóng trang này.'
}
