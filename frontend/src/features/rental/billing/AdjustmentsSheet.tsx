import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { Sheet } from '../../../shared/sheet/Sheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillAdjustmentInput, type BillDetail } from '../rentalApi'
import { hasErrors } from '../rentalForm'
import { SubmitArea } from '../RentalFormParts'
import { useRefreshRental } from '../useRental'
import {
  adjustmentErrors,
  adjustmentFieldsOf,
  emptyRow,
  savedRowsOf,
  toAdjustmentInputs,
  type AdjustmentRow,
} from './adjustmentForm'
import { AdjustmentList } from './AdjustmentList'

/** Sửa khoản cộng, khoản trừ của hoá đơn (PF04, 17.3 bước 2). Lưu là thay cả danh sách. */
export function AdjustmentsSheet({ bill, onClose }: { bill: BillDetail; onClose: () => void }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const [rows, setRows] = useState<readonly AdjustmentRow[]>(() => {
    const saved = savedRowsOf(bill.lines)
    return saved.length === 0 ? [emptyRow()] : saved
  })
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(adjustmentFieldsOf(rows))

  const save = useMutation({
    mutationFn: (adjustments: readonly BillAdjustmentInput[]) =>
      rentalApi.setBillAdjustments(property.id, bill.id, bill.totalAmount, adjustments),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
    onError: async (error) => {
      // Máy khác vừa sửa: đóng bảng là thấy hoá đơn mới
      if (error instanceof ApiError && error.code === 'BILL_CHANGED') {
        await refresh()
      }
    },
  })

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const errors = adjustmentErrors(rows)
    showFieldErrors(errors)
    if (!hasErrors(errors)) {
      save.mutate(toAdjustmentInputs(rows))
    }
  }

  return (
    <Sheet
      title="Khoản cộng, trừ"
      onClose={() => {
        if (!save.isPending) {
          onClose()
        }
      }}
    >
      <form className="form" noValidate onSubmit={handleSubmit}>
        {rows.length === 0 && <p>Hoá đơn không có khoản cộng, trừ nào.</p>}
        <AdjustmentList
          rows={rows}
          addLabel="+ Thêm khoản"
          errors={fieldErrors}
          inputRef={inputRef}
          onChange={setRows}
        />
        <SubmitArea label="Lưu khoản cộng, trừ" isPending={save.isPending} error={save.error} />
      </form>
    </Sheet>
  )
}
