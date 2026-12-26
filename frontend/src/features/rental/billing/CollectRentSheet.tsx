import { useMutation } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { ApiError } from '../../../shared/api/ApiError'
import { sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { useFieldErrors } from '../../../shared/form/useFieldErrors'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import { unclearResultMessageOf } from '../leasing/unclearResult'
import { usePropertyScope } from '../properties/usePropertyScope'
import { FundField } from '../FundField'
import { occurredAtErrorOf, occurredAtToApi } from '../occurredAt'
import { OccurredAtField } from '../OccurredAtField'
import { receiptMutationKey, useIsSavingReceipt, useReceiptKey } from '../../../shared/receiptKey'
import { rentalApi, type Fund } from '../rentalApi'
import { bareRoomCode } from '../rentalLabels'
import { SubmitArea } from '../RentalFormParts'
import { useFunds, useRefreshRental } from '../useRental'
import './billing.css'

interface CollectRentSheetProps {
  leaseId: number
  roomCode: string
  /** Tổng còn nợ của hợp đồng, cả các tháng trước. */
  debt: number
  onClose: () => void
  /** Câu báo đã ghi, hiện ở trang mở bảng này. */
  onSaved: (notice: string) => void
}

/** Thu tiền phòng (PF05, PM10): một lần thu trả hoá đơn cũ nhất trước, không quá tổng còn nợ (17.5 quy tắc 14). */
export function CollectRentSheet(props: CollectRentSheetProps) {
  const { property } = usePropertyScope()
  const query = useFunds(property.id)
  const refresh = useRefreshRental()
  const isSaving = useIsSavingReceipt()

  function close() {
    if (isSaving) {
      return
    }
    props.onClose()
    // Lần gửi chưa rõ kết quả có thể đã ghi: lấy số mới
    void refresh()
  }

  return (
    <Sheet title={`Thu tiền phòng ${bareRoomCode(props.roomCode)}`} onClose={close}>
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(funds) => <CollectRentForm {...props} funds={funds.filter((fund) => fund.isActive)} />}
      </ScreenStateView>
    </Sheet>
  )
}

function CollectRentForm({
  leaseId,
  debt,
  funds,
  onClose,
  onSaved,
}: CollectRentSheetProps & { funds: readonly Fund[] }) {
  const { property } = usePropertyScope()
  const refresh = useRefreshRental()
  // Bấm hay gửi lại nhiều lần chỉ ghi một phiếu (PNT10)
  const { idempotencyKey, settle } = useReceiptKey(`rent:${String(leaseId)}:${String(debt)}`)
  const [amountText, setAmountText] = useState(String(debt))
  const [fund, setFund] = useState(funds[0])
  const [occurredAt, setOccurredAt] = useState('')
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(['amount', 'occurredAt'])
  const amount = Number(amountText)

  const save = useMutation({
    mutationKey: receiptMutationKey,
    mutationFn: (fundId: number) =>
      sendUntilKnown(
        () =>
          rentalApi.collectRent(property.id, leaseId, {
            idempotencyKey,
            amount,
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
      onSaved(`Đã ghi phiếu thu ${formatMoney(amount)}.`)
      onClose()
    },
    onError: async (error) => {
      // Máy khác vừa thu: lấy số nợ mới để người dùng sửa số tiền
      if (error instanceof ApiError && error.code === 'DEBT_EXCEEDED') {
        await refresh()
      }
    },
  })
  const unclearMessage = unclearResultMessageOf(save.error, 'phiếu thu')

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    const isAmountValid = amount > 0 && amount <= debt
    const errors = {
      amount: isAmountValid
        ? undefined
        : `Nhập số tiền lớn hơn 0, tối đa ${formatMoney(debt)} còn nợ`,
      occurredAt: occurredAtErrorOf(occurredAt, [fund], new Date()),
    }
    showFieldErrors(errors)
    if (errors.amount === undefined && errors.occurredAt === undefined && fund !== undefined) {
      save.mutate(fund.id)
    }
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <dl className="rental-lines">
        <div>
          <dt>Còn nợ</dt>
          <dd className="bill-debt">{formatMoney(debt)}</dd>
        </div>
      </dl>
      <RequiredField id="rent-amount" label="Số tiền thu" error={fieldErrors.amount}>
        {(describedBy) => (
          <MoneyInput
            id="rent-amount"
            value={amountText}
            inputRef={inputRef('amount')}
            describedBy={describedBy}
            isRequired
            isInvalid={fieldErrors.amount !== undefined}
            onChange={setAmountText}
          />
        )}
      </RequiredField>
      <div className="rental-chips">
        <button
          type="button"
          className="filter-button"
          aria-pressed={amount === debt}
          onClick={() => {
            setAmountText(String(debt))
          }}
        >
          Thu đủ {formatMoney(debt)}
        </button>
      </div>
      <p className="note">
        {amount > 0 && amount < debt
          ? `Thu một phần: còn nợ ${formatMoney(debt - amount)}, hiện riêng trên hoá đơn tháng sau. `
          : ''}
        Tiền trả hoá đơn cũ nhất trước.
      </p>
      {fund !== undefined && (
        <>
          <FundField label="Hình thức" funds={funds} fund={fund} onChange={setFund} />
          <p className="note">Tiền vào quỹ {fund.name}.</p>
        </>
      )}
      <OccurredAtField
        id="rent-occurred-at"
        value={occurredAt}
        error={fieldErrors.occurredAt}
        inputRef={inputRef('occurredAt')}
        onChange={setOccurredAt}
      />
      <p className="form-error" role="alert">
        {unclearMessage}
      </p>
      <SubmitArea
        label={amount > 0 ? `Ghi phiếu thu ${formatMoney(amount)}` : 'Ghi phiếu thu'}
        isPending={save.isPending}
        error={unclearMessage !== null ? null : save.error}
      />
    </form>
  )
}
