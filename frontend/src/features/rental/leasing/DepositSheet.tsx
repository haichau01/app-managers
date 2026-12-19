import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import { usePropertyScope } from '../properties/usePropertyScope'
import { FundField } from '../FundField'
import { occurredAtErrorOf, occurredAtToApi } from '../occurredAt'
import { OccurredAtField } from '../OccurredAtField'
import { receiptMutationKey, useIsSavingReceipt, useReceiptKey } from '../../../shared/receiptKey'
import { rentalApi, type Fund, type Lease } from '../rentalApi'
import { SubmitArea } from '../RentalFormParts'
import { useFunds, useRefreshRental } from '../useRental'
import { unclearResultMessageOf } from './unclearResult'

interface DepositSheetProps {
  lease: Lease
  onClose: () => void
  /** Câu báo đã ghi, hiện ở trang mở bảng này. */
  onSaved: (notice: string) => void
}

/** Nhận nốt tiền cọc còn thiếu, ví dụ sau khi huỷ phiếu nhận cọc ghi nhầm (PF10). */
export function DepositSheet({ lease, onClose, onSaved }: DepositSheetProps) {
  const { property } = usePropertyScope()
  const query = useFunds(property.id)
  const refresh = useRefreshRental()
  const isSaving = useIsSavingReceipt()

  function close() {
    if (isSaving) {
      return
    }
    onClose()
    // Lần gửi chưa rõ kết quả có thể đã ghi: lấy số mới
    void refresh()
  }

  return (
    <Sheet title="Nhận cọc" onClose={close}>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(funds) => (
          <DepositForm
            lease={lease}
            funds={funds.filter((fund) => fund.isActive)}
            onClose={onClose}
            onSaved={onSaved}
          />
        )}
      </ScreenStateView>
    </Sheet>
  )
}

function DepositForm({
  lease,
  funds,
  onClose,
  onSaved,
}: DepositSheetProps & { funds: readonly Fund[] }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const missingDeposit = lease.depositAmount - lease.depositHeld
  // Bấm hay gửi lại nhiều lần chỉ ghi một phiếu
  const { idempotencyKey, settle } = useReceiptKey(
    `deposit:${String(lease.id)}:${String(missingDeposit)}`,
  )
  const [amount, setAmount] = useState(String(missingDeposit))
  const [fund, setFund] = useState(funds[0])
  const [occurredAt, setOccurredAt] = useState('')
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(['amount', 'occurredAt'])

  const save = useMutation({
    mutationKey: receiptMutationKey,
    mutationFn: (fundId: number) =>
      sendUntilKnown(
        () =>
          rentalApi.receiveDeposit(property.id, lease.id, {
            idempotencyKey,
            amount: Number(amount),
            fundId,
            occurredAt: occurredAtToApi(occurredAt),
          }),
        () => undefined,
      ),
    onSettled: (_, error) => {
      settle(error)
    },
    onSuccess: async () => {
      await refresh()
      onSaved(`Đã ghi phiếu nhận cọc ${formatMoney(Number(amount))}.`)
      onClose()
    },
  })

  const unclearMessage = unclearResultMessageOf(save.error, 'phiếu nhận cọc')

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const isAmountValid = Number(amount) > 0 && Number(amount) <= missingDeposit
    const errors = {
      amount: isAmountValid
        ? undefined
        : `Nhập số tiền lớn hơn 0, tối đa ${formatMoney(missingDeposit)} còn thiếu`,
      occurredAt: occurredAtErrorOf(occurredAt, [fund], new Date()),
    }
    showFieldErrors(errors)
    if (errors.amount === undefined && errors.occurredAt === undefined && fund !== undefined) {
      save.mutate(fund.id)
    }
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <RequiredField id="deposit-amount" label="Số tiền" error={fieldErrors.amount}>
        {(describedBy) => (
          <MoneyInput
            id="deposit-amount"
            value={amount}
            inputRef={inputRef('amount')}
            describedBy={describedBy}
            isRequired
            isInvalid={fieldErrors.amount !== undefined}
            onChange={setAmount}
          />
        )}
      </RequiredField>
      {fund !== undefined && (
        <FundField label="Nhận cọc bằng" funds={funds} fund={fund} onChange={setFund} />
      )}
      <OccurredAtField
        id="deposit-occurred-at"
        value={occurredAt}
        error={fieldErrors.occurredAt}
        inputRef={inputRef('occurredAt')}
        onChange={setOccurredAt}
      />
      <p className="note">Tiền cọc vào quỹ, không tính doanh thu.</p>
      <p className="form-error" role="alert">
        {unclearMessage}
      </p>
      <SubmitArea
        label="Nhận cọc"
        isPending={save.isPending}
        error={unclearMessage !== null ? null : save.error}
      />
    </form>
  )
}
