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
import { ReceivingFundField } from '../ReceivingFundField'
import { rentalApi, type Fund, type Lease } from '../rentalApi'
import { SubmitArea } from '../RentalFormParts'
import { useFunds, useRefreshRental } from '../useRental'
import { unclearResultMessageOf } from './unclearResult'

interface DepositSheetProps {
  lease: Lease
  onClose: () => void
}

/** Nhận nốt tiền cọc còn thiếu, ví dụ sau khi huỷ phiếu nhận cọc ghi nhầm (PF10). */
export function DepositSheet({ lease, onClose }: DepositSheetProps) {
  const { property } = usePropertyScope()
  const query = useFunds(property.id)

  return (
    <Sheet title="Nhận cọc" onClose={onClose}>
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
          />
        )}
      </ScreenStateView>
    </Sheet>
  )
}

function DepositForm({ lease, funds, onClose }: DepositSheetProps & { funds: readonly Fund[] }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  const missingDeposit = lease.depositAmount - lease.depositHeld
  // Mỗi lần mở bảng một mã: bấm hay gửi lại nhiều lần chỉ ghi một phiếu
  const [idempotencyKey] = useState(() => crypto.randomUUID())
  const [amount, setAmount] = useState(String(missingDeposit))
  const [fund, setFund] = useState(funds[0])
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(['amount'])

  const save = useMutation({
    mutationFn: (fundId: number) =>
      sendUntilKnown(
        () =>
          rentalApi.receiveDeposit(property.id, lease.id, {
            idempotencyKey,
            amount: Number(amount),
            fundId,
          }),
        () => undefined,
      ),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  const unclearMessage = unclearResultMessageOf(save.error, 'phiếu nhận cọc')

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const isAmountValid = Number(amount) > 0 && Number(amount) <= missingDeposit
    showFieldErrors(
      isAmountValid
        ? {}
        : { amount: `Nhập số tiền lớn hơn 0, tối đa ${formatMoney(missingDeposit)} còn thiếu` },
    )
    if (isAmountValid && fund !== undefined) {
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
        <ReceivingFundField label="Nhận cọc bằng" funds={funds} fund={fund} onChange={setFund} />
      )}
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
