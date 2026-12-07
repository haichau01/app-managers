import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import {
  instantOfVietnamDateTimeInput,
  vietnamDateTimeInputOf,
} from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { Sheet } from '../../../shared/sheet/Sheet'
import type { PaymentOptions, PaymentRequest } from '../sales/salesApi'
import { ordersQueryKey } from '../sales/salesApi'
import { orderDetailPath } from '../sales/salesPaths'
import { usePaymentOptions } from '../sales/ui/salesQueries'
import { offlineSyncApi, pendingOrdersQueryKey } from './offlineSyncApi'
import type { PendingOrderView } from './PendingOrdersTab'
import { recordEffectOf, type RecordEffect } from './recordEffect'
import './offlineSync.css'

// Giá trị ô "Nhận tiền bằng" khi giữ các khoản của đơn gốc
const originalPayments = ''

/**
 * Ghi đơn vướng thành hoá đơn riêng (mục 4.10, quy tắc 6, 8, 9). Hiện trước số thực giữ, số máy chủ tính và phần thu
 * khác hoặc phần giảm thêm. Chủ tiệm chọn lại hình thức, tài khoản hoặc giờ bán nếu đó là chỗ vướng.
 */
export function RecordPendingSheet({
  order,
  onClose,
}: {
  order: PendingOrderView
  onClose: () => void
}) {
  const optionsQuery = usePaymentOptions()
  return (
    <Sheet title={`Ghi đơn ${order.summary.temporaryCode}`} onClose={onClose}>
      <ScreenStateView
        state={queryScreenState(optionsQuery)}
        emptyMessage=""
        onRetry={() => {
          void optionsQuery.refetch()
        }}
      >
        {(options) => <RecordPendingForm order={order} options={options} onClose={onClose} />}
      </ScreenStateView>
    </Sheet>
  )
}

interface RecordPendingFormProps {
  order: PendingOrderView
  options: PaymentOptions
  onClose: () => void
}

function RecordPendingForm({ order, options, onClose }: RecordPendingFormProps) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const originalSoldAt = vietnamDateTimeInputOf(new Date(order.original.soldAt))
  const [soldAt, setSoldAt] = useState(originalSoldAt)
  const [methodValue, setMethodValue] = useState(originalPayments)
  const defaultAccountId =
    options.accounts.find((account) => account.isDefault)?.id ?? options.accounts[0]?.id ?? null
  const [fundId, setFundId] = useState<number | null>(defaultAccountId)
  const method = options.paymentMethods.find((candidate) => String(candidate.id) === methodValue)
  const isTransfer = method?.kind === 'BANK_TRANSFER'
  const effect = recordEffectOf(order.summary.amountKept, order.summary.serverAmountDue)
  // Đơn gốc là đơn lưu tạm: đơn đó không tự đổi, chủ tiệm kiểm tra và huỷ nếu còn (quy tắc 9)
  const wasSavedDraft = order.original.checkout.order.version !== null
  const soldAtError = soldAtErrorOf(soldAt)
  const hasNoAccount = isTransfer && options.accounts.length === 0

  const record = useMutation({
    mutationFn: () => {
      const payments: PaymentRequest[] | undefined =
        method === undefined
          ? undefined
          : [
              {
                paymentMethodId: method.id,
                fundId: isTransfer ? fundId : null,
                amount: order.summary.amountKept,
              },
            ]
      return offlineSyncApi.record(order.summary.id, {
        ...(payments === undefined ? {} : { payments }),
        ...(soldAt === originalSoldAt ? {} : { soldAt: instantOfVietnamDateTimeInput(soldAt) }),
      })
    },
    onSuccess: async (orderId) => {
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: pendingOrdersQueryKey }),
        queryClient.invalidateQueries({ queryKey: ordersQueryKey }),
      ])
      onClose()
      await navigate(orderDetailPath(orderId))
    },
  })

  return (
    <form
      className="form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        record.mutate()
      }}
    >
      <dl className="cart-totals">
        <div>
          <dt>Thực giữ (đã trừ tiền thối)</dt>
          <dd className="amount">{formatMoney(order.summary.amountKept)}</dd>
        </div>
        <div>
          <dt>Máy chủ tính</dt>
          <dd className="amount">{formatMoney(order.summary.serverAmountDue)}</dd>
        </div>
      </dl>
      <p className="sync-warning">{effectText(effect)}</p>
      {wasSavedDraft && (
        <p className="note">Đơn lưu tạm gốc không tự đổi. Kiểm tra ở Đơn hàng và huỷ nếu còn.</p>
      )}
      <div className="field">
        <label className="field-label" htmlFor="record-sold-at">
          Giờ bán
        </label>
        <input
          id="record-sold-at"
          className="text-input"
          type="datetime-local"
          value={soldAt}
          aria-invalid={soldAtError !== null}
          aria-describedby={soldAtError === null ? undefined : 'record-sold-at-error'}
          onChange={(event) => {
            setSoldAt(event.target.value)
          }}
        />
        {soldAtError !== null && (
          <p id="record-sold-at-error" className="form-error">
            {soldAtError}
          </p>
        )}
      </div>
      <div className="field">
        <label className="field-label" htmlFor="record-method">
          Nhận tiền bằng
        </label>
        <select
          id="record-method"
          className="text-input"
          value={methodValue}
          onChange={(event) => {
            setMethodValue(event.target.value)
          }}
        >
          <option value={originalPayments}>Như đơn gốc</option>
          {options.paymentMethods.map((candidate) => (
            <option key={candidate.id} value={candidate.id}>
              {candidate.name}
            </option>
          ))}
        </select>
      </div>
      {hasNoAccount && <p className="form-error">Chưa có tài khoản nhận tiền</p>}
      {isTransfer && !hasNoAccount && (
        <div className="field">
          <label className="field-label" htmlFor="record-fund">
            Vào tài khoản
          </label>
          <select
            id="record-fund"
            className="text-input"
            value={fundId ?? ''}
            onChange={(event) => {
              setFundId(Number(event.target.value))
            }}
          >
            {options.accounts.map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </select>
        </div>
      )}
      {record.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(record.error)}
        </p>
      )}
      <div className="sheet-actions">
        <button type="button" className="button" disabled={record.isPending} onClick={onClose}>
          Ở lại
        </button>
        <button
          type="submit"
          className="button-primary"
          disabled={record.isPending || soldAtError !== null || (isTransfer && fundId === null)}
        >
          {record.isPending ? 'Đang ghi...' : 'Ghi thành hoá đơn'}
        </button>
      </div>
    </form>
  )
}

// Máy chủ cũng từ chối giờ ở tương lai (SOLD_AT_IN_FUTURE); báo trước để chủ tiệm khỏi phải gửi
function soldAtErrorOf(value: string): string | null {
  if (value === '') {
    return 'Chọn giờ bán.'
  }
  if (new Date(instantOfVietnamDateTimeInput(value)) > new Date()) {
    return 'Giờ bán ở sau giờ hiện tại. Chọn lại giờ bán.'
  }
  return null
}

function effectText(effect: RecordEffect): string {
  switch (effect.kind) {
    case 'EXACT':
      return `Hoá đơn ${formatMoney(effect.invoiceAmount)}.`
    case 'EXCESS':
      return `Hoá đơn ${formatMoney(effect.invoiceAmount)}, phần dư ${formatMoney(effect.excess)} ghi phiếu thu khác vào quỹ đã nhận.`
    case 'SHORTFALL':
      return `Giảm thêm ${formatMoney(effect.extraDiscount)} vào giảm giá cả đơn, hoá đơn ${formatMoney(effect.invoiceAmount)}.`
  }
}
