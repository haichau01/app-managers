import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { formatMoney } from '../../../shared/format/money'
import { showFieldErrorsInForm } from '../../../shared/form/showFieldErrorsInForm'
import { Sheet } from '../../../shared/sheet/Sheet'
import { offlineSyncApi, pendingOrdersQueryKey } from './offlineSyncApi'
import type { PendingOrderView } from './PendingOrdersTab'

// PendingOrder.MinNoteLength, MaxNoteLength ở máy chủ (M25)
const minReasonLength = 3
const maxReasonLength = 200

/** Bỏ đơn vướng khi thực tế không giữ tiền hoặc đã trả lại khách; bắt buộc lý do (mục 4.10, quy tắc 6). */
export function DiscardPendingSheet({
  order,
  onClose,
}: {
  order: PendingOrderView
  onClose: () => void
}) {
  const queryClient = useQueryClient()
  const [reason, setReason] = useState('')
  const [reasonError, setReasonError] = useState('')
  const discard = useMutation({
    mutationFn: (text: string) => offlineSyncApi.discard(order.summary.id, text),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: pendingOrdersQueryKey })
      onClose()
    },
  })

  return (
    <Sheet
      title={`Bỏ đơn ${order.summary.temporaryCode}`}
      onClose={() => {
        if (!discard.isPending) {
          onClose()
        }
      }}
    >
      <form
        className="form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault()
          const trimmed = reason.trim()
          if (trimmed.length < minReasonLength || trimmed.length > maxReasonLength) {
            showFieldErrorsInForm(event.currentTarget, () => {
              setReasonError(
                `Lý do từ ${String(minReasonLength)} đến ${String(maxReasonLength)} ký tự`,
              )
            })
            return
          }
          setReasonError('')
          discard.mutate(trimmed)
        }}
      >
        <p>
          Chỉ bỏ khi thực tế không giữ {formatMoney(order.summary.amountKept)} hoặc đã trả lại
          khách. Đơn bỏ không vào doanh thu, quỹ.
        </p>
        <div className="field">
          <label className="field-label" htmlFor="discard-reason">
            Lý do bỏ{' '}
            <span className="required-mark" aria-hidden="true">
              *
            </span>
          </label>
          <input
            id="discard-reason"
            className="text-input"
            value={reason}
            maxLength={maxReasonLength}
            aria-required="true"
            aria-invalid={reasonError !== ''}
            aria-describedby={reasonError === '' ? undefined : 'discard-reason-error'}
            onChange={(event) => {
              setReason(event.target.value)
            }}
          />
          {reasonError && (
            <p id="discard-reason-error" className="field-error">
              {reasonError}
            </p>
          )}
        </div>
        {discard.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(discard.error)}
          </p>
        )}
        <div className="sheet-actions">
          <button type="button" className="button" disabled={discard.isPending} onClick={onClose}>
            Ở lại
          </button>
          <button type="submit" className="button button-danger" disabled={discard.isPending}>
            {discard.isPending ? 'Đang bỏ...' : 'Bỏ đơn'}
          </button>
        </div>
      </form>
    </Sheet>
  )
}
