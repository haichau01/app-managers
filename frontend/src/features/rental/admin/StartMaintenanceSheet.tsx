import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { emptyToNull } from '../../../shared/form/emptyToNull'
import { OptionalField } from '../../../shared/form/OptionalField'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { Sheet } from '../../../shared/sheet/Sheet'
import { rentalApi } from '../rentalApi'
import { useRefreshRental } from '../useRental'

const maxReasonLength = 200

interface StartMaintenanceSheetProps {
  property: { readonly id: number; readonly name: string }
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
        <p>
          Người quản lý khu vẫn xem được nhưng không ghi được gì cho đến khi bạn tắt bảo trì. Khu
          khác và phần rửa xe không bị ảnh hưởng.
        </p>
        <OptionalField id="maintenance-reason" label="Lý do">
          {(describedBy) => (
            <input
              id="maintenance-reason"
              className="text-input"
              type="text"
              maxLength={maxReasonLength}
              autoComplete="off"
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
        <div className="sheet-actions">
          <button
            type="button"
            className="button"
            disabled={start.isPending}
            onClick={closeUnlessSending}
          >
            Ở lại
          </button>
          <button
            type="submit"
            className="button button-danger"
            disabled={start.isPending || !isOnline}
          >
            {start.isPending ? 'Đang lưu...' : 'Xác nhận bật bảo trì'}
          </button>
        </div>
      </form>
    </Sheet>
  )
}
