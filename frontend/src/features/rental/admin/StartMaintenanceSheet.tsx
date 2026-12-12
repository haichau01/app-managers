import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { OptionalField } from '../../../shared/form/OptionalField'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { Sheet } from '../../../shared/sheet/Sheet'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { useRefreshRental } from '../useRental'

const maxReasonLength = 200

interface StartMaintenanceSheetProps {
  property: PropertySummary
  onClose: () => void
}

/** Hỏi lại trước khi bật bảo trì (PF21): người quản lý khu không ghi gì được cho đến khi tắt. */
export function StartMaintenanceSheet({ property, onClose }: StartMaintenanceSheetProps) {
  const refresh = useRefreshRental()
  const isOnline = useOnlineStatus()
  const [reason, setReason] = useState('')
  const start = useMutation({
    mutationFn: () => rentalApi.startMaintenance(property.id, emptyToNull(reason)),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })
  const closeUnlessSending = () => {
    if (!start.isPending) {
      onClose()
    }
  }

  return (
    <Sheet title={`Bật bảo trì ${property.name}?`} onClose={closeUnlessSending}>
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          start.mutate()
        }}
      >
        <ul className="maintenance-effects">
          <li>
            {property.managerNames.length === 0
              ? 'Quản lý nhà trọ'
              : property.managerNames.join(', ')}{' '}
            chỉ <strong>xem</strong> được {property.name}, không thu tiền, không sửa được gì.
          </li>
          <li>Bạn vẫn sửa được mọi dữ liệu.</li>
          <li>
            Nhớ <strong>Tắt bảo trì</strong> khi xong để quản lý làm việc lại.
          </li>
        </ul>
        <OptionalField id="maintenance-reason" label="Lý do (ghi vào nhật ký)">
          {(describedBy) => (
            <input
              id="maintenance-reason"
              className="text-input"
              type="text"
              maxLength={maxReasonLength}
              autoComplete="off"
              placeholder="Ví dụ: sửa chỉ số điện tháng 11"
              value={reason}
              aria-describedby={describedBy}
              onChange={(event) => {
                setReason(event.target.value)
              }}
            />
          )}
        </OptionalField>
        <p className="form-error" role="alert">
          {start.error && errorMessageOf(start.error)}
        </p>
        <OfflineSaveNote isOnline={isOnline} />
        <button
          type="submit"
          className="button-primary full-width"
          disabled={start.isPending || !isOnline}
        >
          {start.isPending ? 'Đang lưu...' : 'Xác nhận bật bảo trì'}
        </button>
        <button
          type="button"
          className="button full-width"
          disabled={start.isPending}
          onClick={closeUnlessSending}
        >
          Ở lại
        </button>
      </form>
    </Sheet>
  )
}
