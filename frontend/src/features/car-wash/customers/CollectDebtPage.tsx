import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { PageHeader } from '../../../shared/PageHeader'
import { useNavigate, useParams, useSearchParams } from 'react-router'
import { ApiError } from '../../../shared/api/ApiError'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ResultUnknownError, sendUntilKnown } from '../../../shared/api/sendUntilKnown'
import { formatDate, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { MoneyInput } from '../../../shared/form/MoneyInput'
import { RequiredField } from '../../../shared/form/RequiredField'
import { combineScreenStates } from '../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { receivingFundFor } from '../sales/domain/paymentForm'
import type { PaymentOption, PaymentOptions } from '../sales/salesApi'
import { orderDetailPath } from '../sales/salesPaths'
import { usePaymentOptions } from '../sales/ui/salesQueries'
import {
  customersApi,
  type AllocationMode,
  type CustomerDetail,
  type DebtCollectionRequest,
} from './customersApi'
import { customerDetailPath } from './customersPaths'
import { previewDebtCollection } from '../../../calculations/debtCollection'
import { useCustomer, useRefreshCustomers } from './useCustomers'
import './customers.css'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useReceiptKey } from '../../../shared/receiptKey'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'

const debtExceededCode = 'DEBT_EXCEEDED'

/** M22: ghi tiền khách trả nợ (F42), cả hai vai trò. Mở từ M09 thì kèm hoá đơn và về lại M09 khi xong. */
export function CollectDebtPage() {
  const customerId = Number(useParams().customerId)
  const [searchParams] = useSearchParams()
  const fromOrderId = Number(searchParams.get('orderId')) || null
  const customerQuery = useCustomer(customerId)
  const optionsQuery = usePaymentOptions()
  const backPath =
    fromOrderId === null ? customerDetailPath(customerId) : orderDetailPath(fromOrderId)

  return (
    <div className="collect-debt-page">
      <PageHeader
        title="Thu nợ"
        back={{ to: backPath, label: fromOrderId === null ? 'Khách hàng' : 'Đơn hàng' }}
      />
      <ScreenStateView
        state={combineScreenStates(
          queryScreenState(customerQuery),
          queryScreenState(optionsQuery),
          (customer, options) => ({ customer, options }),
        )}
        emptyMessage=""
        onRetry={() => {
          void customerQuery.refetch()
          void optionsQuery.refetch()
        }}
      >
        {({ customer, options }) => (
          <CollectDebtForm
            customer={customer}
            options={options}
            fromOrderId={fromOrderId}
            backPath={backPath}
            onDebtChanged={() => {
              void customerQuery.refetch()
            }}
          />
        )}
      </ScreenStateView>
    </div>
  )
}

interface CollectDebtFormProps {
  customer: CustomerDetail
  options: PaymentOptions
  fromOrderId: number | null
  backPath: string
  onDebtChanged: () => void
}

function CollectDebtForm({
  customer,
  options,
  fromOrderId,
  backPath,
  onDebtChanged,
}: CollectDebtFormProps) {
  const fromInvoice = customer.owedInvoices.find((invoice) => invoice.orderId === fromOrderId)
  const firstMethod =
    options.paymentMethods.find((method) => method.kind === 'CASH') ?? options.paymentMethods[0]
  // Bấm hay gửi lại nhiều lần chỉ thu một lần (NT19); chưa rõ kết quả mà mở lại form thì vẫn dùng mã cũ
  const { idempotencyKey, settle } = useReceiptKey(
    `debt:${String(customer.id)}:${String(customer.remainingDebt)}`,
  )
  const isOnline = useOnlineStatus()
  const [mode, setMode] = useState<AllocationMode>(
    fromInvoice === undefined ? 'OLDEST_FIRST' : 'SINGLE_INVOICE',
  )
  const [chosenOrderId, setOrderId] = useState<number | null>(
    fromInvoice?.orderId ?? customer.owedInvoices[0]?.orderId ?? null,
  )
  // Nợ tải lại sau DEBT_EXCEEDED có thể không còn hoá đơn đã chọn: dùng hoá đơn đầu tiên, khớp với ô chọn đang hiện
  const orderId = customer.owedInvoices.some((invoice) => invoice.orderId === chosenOrderId)
    ? chosenOrderId
    : (customer.owedInvoices[0]?.orderId ?? null)
  const [method, setMethod] = useState<PaymentOption | undefined>(firstMethod)
  const [fundId, setFundId] = useState(
    firstMethod === undefined ? null : receivingFundFor(firstMethod, options),
  )
  const debtLimitOf = (nextMode: AllocationMode, nextOrderId: number | null) =>
    nextMode === 'OLDEST_FIRST'
      ? customer.remainingDebt
      : (customer.owedInvoices.find((invoice) => invoice.orderId === nextOrderId)?.remaining ?? 0)
  // M22: điền sẵn toàn bộ số nợ; mở từ M09 thì nợ của hoá đơn đó
  const [amountDigits, setAmountDigits] = useState(String(debtLimitOf(mode, orderId)))
  const [isChecking, setIsChecking] = useState(false)
  const navigate = useNavigate()
  const refresh = useRefreshCustomers()
  const collect = useMutation({
    mutationFn: (request: DebtCollectionRequest) =>
      sendUntilKnown(
        () => customersApi.collectDebt(request),
        () => {
          setIsChecking(true)
        },
      ),
    onSettled: (_, error) => {
      settle(error)
      setIsChecking(false)
    },
  })

  if (customer.remainingDebt === 0 || method === undefined) {
    return (
      <p className="note">
        {method === undefined
          ? 'Chưa có hình thức thanh toán nào đang dùng.'
          : `${customer.name} không còn nợ.`}
      </p>
    )
  }

  const isCash = method.kind === 'CASH'
  const received = Number(amountDigits === '' ? '0' : amountDigits)
  const preview = previewDebtCollection(
    BigInt(received),
    isCash,
    BigInt(debtLimitOf(mode, orderId)),
    BigInt(customer.remainingDebt),
  )
  const needsAccount = !isCash && fundId === null

  function changeAllocation(nextMode: AllocationMode, nextOrderId: number | null) {
    setMode(nextMode)
    setOrderId(nextOrderId)
    setAmountDigits(String(debtLimitOf(nextMode, nextOrderId)))
  }

  return (
    <form
      className="form"
      noValidate
      onSubmit={(event) => {
        event.preventDefault()
        if (!preview.ok || needsAccount) {
          return
        }
        collect.mutate(
          {
            idempotencyKey,
            customerId: customer.id,
            paymentMethodId: method.id,
            fundId: isCash ? null : fundId,
            received,
            allocationMode: mode,
            orderId: mode === 'SINGLE_INVOICE' ? orderId : null,
          },
          {
            onSuccess: (receipt) => {
              const change =
                receipt.changeAmount > 0 ? ` Tiền thối ${formatMoney(receipt.changeAmount)}.` : ''
              void refresh().then(() =>
                navigate(backPath, {
                  state: {
                    notice: `Đã thu nợ ${receipt.code}: ${formatMoney(receipt.amount)}.${change}`,
                  },
                }),
              )
            },
            onError: (error) => {
              if (error instanceof ApiError && error.code === debtExceededCode) {
                onDebtChanged()
              }
            },
          },
        )
      }}
    >
      <dl className="total-card">
        <div>
          <dt>{customer.name} còn nợ</dt>
          <dd className="amount danger-amount">{formatMoney(customer.remainingDebt)}</dd>
        </div>
      </dl>
      {fromOrderId !== null && fromInvoice === undefined && (
        <p className="customer-warning">Hoá đơn này đã hết nợ. Có thể thu các hoá đơn khác.</p>
      )}
      <fieldset className="plain-fieldset">
        <legend className="field-label">Trừ vào</legend>
        <div className="segmented allocation-modes">
          <label className="segmented-option">
            <input
              type="radio"
              name="allocation-mode"
              checked={mode === 'OLDEST_FIRST'}
              onChange={() => {
                changeAllocation('OLDEST_FIRST', orderId)
              }}
            />
            Hoá đơn cũ nhất trước
          </label>
          <label className="segmented-option">
            <input
              type="radio"
              name="allocation-mode"
              checked={mode === 'SINGLE_INVOICE'}
              onChange={() => {
                changeAllocation('SINGLE_INVOICE', orderId)
              }}
            />
            Một hoá đơn
          </label>
        </div>
        {mode === 'SINGLE_INVOICE' && (
          <div className="field">
            <label className="visually-hidden" htmlFor="collect-invoice">
              Hoá đơn
            </label>
            <select
              id="collect-invoice"
              className="text-input"
              value={orderId ?? ''}
              onChange={(event) => {
                changeAllocation('SINGLE_INVOICE', Number(event.target.value))
              }}
            >
              {customer.owedInvoices.map((invoice) => (
                <option key={invoice.orderId} value={invoice.orderId}>
                  {invoice.invoiceCode} ({formatDate(vietnamDateOf(new Date(invoice.completedAt)))})
                  còn nợ {formatMoney(invoice.remaining)}
                </option>
              ))}
            </select>
          </div>
        )}
      </fieldset>
      <div
        className="filter-buttons filter-segments payment-methods"
        role="group"
        aria-label="Hình thức"
      >
        {options.paymentMethods.map((candidate) => (
          <button
            key={candidate.id}
            type="button"
            className="filter-button"
            aria-pressed={candidate.id === method.id}
            onClick={() => {
              setMethod(candidate)
              setFundId(receivingFundFor(candidate, options))
            }}
          >
            {candidate.name}
          </button>
        ))}
      </div>
      {!isCash && <AccountField options={options} fundId={fundId} onChange={setFundId} />}
      <div className="main-amount">
        <RequiredField
          id="collect-amount"
          label={isCash ? 'Khách đưa' : 'Số tiền'}
          error={preview.ok ? undefined : preview.reason}
        >
          {(describedBy) => (
            <MoneyInput
              id="collect-amount"
              value={amountDigits}
              describedBy={describedBy}
              isRequired
              isInvalid={!preview.ok}
              onChange={setAmountDigits}
            />
          )}
        </RequiredField>
      </div>
      {preview.ok && (
        <dl className="collect-debt-totals">
          <div>
            <dt>Trừ nợ</dt>
            <dd className="amount">{formatMoney(preview.collected)}</dd>
          </div>
          {isCash && (
            <div>
              <dt>Tiền thối</dt>
              <dd className="amount">{formatMoney(preview.changeAmount)}</dd>
            </div>
          )}
          <div>
            <dt>Còn nợ sau khi thu</dt>
            <dd className="amount">{formatMoney(preview.remainingAfter)}</dd>
          </div>
        </dl>
      )}
      <CollectError error={collect.error} />
      <OfflineSaveNote isOnline={isOnline} />
      <button
        type="submit"
        className="button-primary full-width sticky-action"
        disabled={!isOnline || !preview.ok || needsAccount || collect.isPending}
      >
        {savingLabel(collect.isPending, isChecking)}
      </button>
    </form>
  )
}

interface AccountFieldProps {
  options: PaymentOptions
  fundId: number | null
  onChange: (fundId: number) => void
}

function AccountField({ options, fundId, onChange }: AccountFieldProps) {
  if (options.accounts.length === 0) {
    return (
      <p className="form-error" role="alert">
        Chưa có tài khoản nhận tiền.
      </p>
    )
  }
  return (
    <div className="field">
      <label className="field-label" htmlFor="collect-fund">
        Vào tài khoản
      </label>
      <select
        id="collect-fund"
        className="text-input"
        value={fundId ?? ''}
        onChange={(event) => {
          onChange(Number(event.target.value))
        }}
      >
        {fundId === null && <option value="">Chọn tài khoản</option>}
        {options.accounts.map((account) => (
          <option key={account.id} value={account.id}>
            {account.isDefault ? `${account.name} (mặc định)` : account.name}
          </option>
        ))}
      </select>
    </div>
  )
}

/** Chưa rõ kết quả: bấm lại an toàn vì cùng mã chống trùng. Nợ vừa đổi trên máy khác: đã tải lại (M22). */
function CollectError({ error }: { error: Error | null }) {
  if (error === null) {
    return null
  }
  if (error instanceof ResultUnknownError) {
    return (
      <p className="form-error" role="alert">
        Chưa rõ đã thu nợ chưa. Đừng thu tiền lần nữa. Kiểm tra mạng rồi bấm Thu nợ lần nữa, phiếu
        chỉ ghi một lần.
      </p>
    )
  }
  return (
    <p className="form-error" role="alert">
      {errorMessageOf(error)}
    </p>
  )
}

function savingLabel(isPending: boolean, isChecking: boolean): string {
  if (!isPending) {
    return 'Thu nợ'
  }
  return isChecking ? 'Đang kiểm tra kết quả...' : 'Đang lưu...'
}
