import { DeleteCarWashItem } from '../trash/DeleteCarWashItem'
import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { useSession } from '../../auth/session'
import { canDeleteUsedItems, canManageCarWash } from '../../auth/userRole'
import { labelWhileSending } from '../../../shared/form/labelWhileSending'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { formatDate, formatDateTime, vietnamDateOf } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { PageHeader } from '../../../shared/PageHeader'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { CancelReasonSheet } from '../../../shared/sheet/CancelReasonSheet'
import { ConfirmPanel } from '../../../shared/ConfirmPanel'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { orderDetailPath } from '../sales/salesPaths'
import {
  customersApi,
  type CustomerAction,
  type CustomerDetail,
  type DebtReceiptSummary,
  type OwedInvoice,
} from './customersApi'
import { collectDebtPath, customersPath } from './customersPaths'
import { CustomerLabels } from './CustomerLabels'
import { CustomerSheet } from './CustomerSheet'
import { useCustomer, useRefreshCustomers } from './useCustomers'
import './customers.css'

/**
 * Chi tiết khách (M21): thông tin, còn nợ, hoá đơn còn nợ, lịch sử thu nợ. Sửa, Thu nợ (cả hai vai trò); Cho phép nợ,
 * Ngừng dùng, Huỷ phiếu thu nợ (chủ tiệm).
 */
export function CustomerDetailPage() {
  const customerId = Number(useParams().customerId)
  const customerQuery = useCustomer(customerId)
  const [notice] = useNoticeFromPreviousPage()
  return (
    <div className="customers-page">
      {/* Đang tải hoặc lỗi chưa có tên khách, vẫn cần đường quay lại */}
      {customerQuery.data === undefined && <PageHeader back={{ to: '..', label: 'Khách hàng' }} />}
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(customerQuery)}
        emptyMessage=""
        onRetry={() => {
          void customerQuery.refetch()
        }}
      >
        {(customer) => <CustomerView customer={customer} />}
      </ScreenStateView>
    </div>
  )
}

function CustomerView({ customer }: { customer: CustomerDetail }) {
  const { user } = useSession()
  const [isEditing, setIsEditing] = useState(false)
  const [isConfirmingDeactivate, setIsConfirmingDeactivate] = useState(false)
  const refresh = useRefreshCustomers()
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const action = useMutation({
    mutationFn: (customerAction: CustomerAction) => customersApi.act(customer.id, customerAction),
    onSettled: refresh,
  })
  const isSending = (actions: readonly CustomerAction[]) =>
    action.isPending && actions.includes(action.variables)

  return (
    <>
      <PageHeader
        title={customer.name}
        back={{ to: '..', label: 'Khách hàng' }}
        actions={<CustomerLabels customer={customer} />}
      />
      {/* Thông tin và các nút gom trong một thẻ để không trôi giữa nền trang */}
      <section className="customer-card" aria-label="Thông tin khách">
        <dl className="customer-details fact-rows">
          <div>
            <dt>Số điện thoại</dt>
            <dd>{customer.phone ?? 'Chưa có'}</dd>
          </div>
          <div>
            <dt>Biển số</dt>
            <dd>{customer.licensePlate ?? 'Chưa có'}</dd>
          </div>
          <div>
            <dt>Còn nợ</dt>
            <dd className={customer.remainingDebt > 0 ? 'amount danger-amount' : 'amount'}>
              {formatMoney(customer.remainingDebt)}
            </dd>
          </div>
        </dl>
        {customer.remainingDebt > 0 && (
          <Link className="button-primary full-width" to={collectDebtPath(customer.id, null)}>
            Thu nợ
          </Link>
        )}
        {action.error && (
          <p className="form-error" role="alert">
            {errorMessageOf(action.error)}
          </p>
        )}
        <OfflineSaveNote isOnline={isOnline} />
        <div className="customer-actions">
          <button
            type="button"
            className="button"
            onClick={() => {
              setIsEditing(true)
            }}
          >
            Sửa
          </button>
          {canManageCarWash(user.role) && (
            <>
              <button
                type="button"
                className="button"
                disabled={!isOnline || action.isPending}
                onClick={() => {
                  action.mutate(customer.canOweDebt ? 'disallow-debt' : 'allow-debt')
                }}
              >
                {labelWhileSending(
                  isSending(['allow-debt', 'disallow-debt']),
                  customer.canOweDebt ? 'Không cho nợ nữa' : 'Cho phép nợ',
                )}
              </button>
              {/* Ngừng dùng là nút nguy hiểm, đặt xa và hỏi lại (8.3); Dùng lại không cần hỏi */}
              <button
                type="button"
                className={
                  customer.isActive ? 'button button-danger customer-deactivate' : 'button'
                }
                disabled={!isOnline || action.isPending}
                onClick={() => {
                  if (customer.isActive) {
                    setIsConfirmingDeactivate(true)
                    return
                  }
                  action.mutate('activate')
                }}
              >
                {labelWhileSending(
                  isSending(['activate', 'deactivate']),
                  customer.isActive ? 'Ngừng dùng' : 'Dùng lại',
                )}
              </button>
              <DeleteCarWashItem
                kind="CUSTOMER"
                entityId={customer.id}
                label="Xoá khách"
                name={customer.name}
                nextPath={customersPath}
              />
            </>
          )}
        </div>
      </section>
      {isConfirmingDeactivate && (
        <ConfirmPanel
          label="Ngừng dùng khách"
          question={`Ngừng dùng khách ${customer.name}? Sau này bấm Dùng lại để mở lại.`}
        >
          <div className="confirm-actions">
            <button
              type="button"
              className="button"
              onClick={() => {
                setIsConfirmingDeactivate(false)
              }}
            >
              Không
            </button>
            <button
              type="button"
              className="button button-danger"
              disabled={!isOnline || action.isPending}
              onClick={() => {
                action.mutate('deactivate', {
                  onSettled: () => {
                    setIsConfirmingDeactivate(false)
                  },
                })
              }}
            >
              Đồng ý ngừng dùng
            </button>
          </div>
        </ConfirmPanel>
      )}
      <OwedInvoices invoices={customer.owedInvoices} />
      <DebtReceipts
        receipts={customer.debtReceipts}
        canCancel={canManageCarWash(user.role)}
        canDelete={canDeleteUsedItems(user.role)}
      />
      {isEditing && (
        <CustomerSheet
          customer={customer}
          onSaved={() => {
            setIsEditing(false)
          }}
          onClose={() => {
            setIsEditing(false)
          }}
        />
      )}
    </>
  )
}

/** Hoá đơn còn nợ, cũ nhất trước; bấm mở M09 (thu ngân chỉ mở được hoá đơn hôm nay, máy chủ chặn). */
function OwedInvoices({ invoices }: { invoices: readonly OwedInvoice[] }) {
  if (invoices.length === 0) {
    return null
  }
  return (
    <section className="customer-section" aria-label="Hoá đơn còn nợ">
      <h2 className="section-label">Hoá đơn còn nợ</h2>
      <ul className="card-rows">
        {invoices.map((invoice) => (
          <li key={invoice.orderId}>
            <OwedInvoiceRow invoice={invoice} />
          </li>
        ))}
      </ul>
    </section>
  )
}

// Bảng 2.2: thu ngân không mở được hoá đơn ngày trước, máy chủ không gửi phải trả, ghi nợ của hoá đơn đó
function OwedInvoiceRow({ invoice }: { invoice: OwedInvoice }) {
  const heading = (
    <>
      <span className="customer-row-name">
        {invoice.invoiceCode} · {formatDate(vietnamDateOf(new Date(invoice.completedAt)))}
      </span>
      <span className="customer-debt">Còn nợ {formatMoney(invoice.remaining)}</span>
    </>
  )
  if (invoice.amountDue === null || invoice.debtAmount === null) {
    return <div className="customer-row">{heading}</div>
  }
  return (
    <Link className="customer-row" to={orderDetailPath(invoice.orderId)}>
      {heading}
      <span className="note">
        Phải trả {formatMoney(invoice.amountDue)}, ghi nợ {formatMoney(invoice.debtAmount)}
      </span>
    </Link>
  )
}

function DebtReceipts({
  receipts,
  canCancel,
  canDelete,
}: {
  receipts: readonly DebtReceiptSummary[]
  canCancel: boolean
  canDelete: boolean
}) {
  const [cancelling, setCancelling] = useState<DebtReceiptSummary | null>(null)
  if (receipts.length === 0) {
    return null
  }
  return (
    <section className="customer-section" aria-label="Lịch sử thu nợ">
      <h2 className="section-label">Lịch sử thu nợ</h2>
      <ul className="card-rows">
        {receipts.map((receipt) => (
          <li key={receipt.id} className="customer-row">
            <span className="customer-row-name">
              {receipt.code} · {formatMoney(receipt.amount)}
            </span>
            <span className="note">
              {formatDateTime(receipt.occurredAt)} · {receipt.paymentMethodName} ·{' '}
              {receipt.createdByName}
            </span>
            {receipt.status === 'CANCELLED' && (
              <span className="note">Đã huỷ. Lý do: {receipt.cancelReason}</span>
            )}
            <div className="customer-actions">
              {canCancel && receipt.status === 'ACTIVE' && (
                <button
                  type="button"
                  className="button button-danger"
                  onClick={() => {
                    setCancelling(receipt)
                  }}
                >
                  Huỷ phiếu
                </button>
              )}
              {canDelete && (
                <DeleteCarWashItem
                  kind="DEBT_RECEIPT"
                  entityId={receipt.id}
                  label="Xoá phiếu"
                  name={receipt.code}
                  isInList
                />
              )}
            </div>
          </li>
        ))}
      </ul>
      {cancelling !== null && (
        <CancelDebtReceiptSheet
          receipt={cancelling}
          onClose={() => {
            setCancelling(null)
          }}
        />
      )}
    </section>
  )
}

/** Huỷ phiếu thu nợ kèm lý do (chủ tiệm, 6.5 quy tắc 4): nợ tăng lại, phiếu thu quỹ đi kèm cũng bị huỷ. */
function CancelDebtReceiptSheet({
  receipt,
  onClose,
}: {
  receipt: DebtReceiptSummary
  onClose: () => void
}) {
  const refresh = useRefreshCustomers()
  const cancel = useMutation({
    mutationFn: (trimmedReason: string) =>
      customersApi.cancelDebtReceipt(receipt.id, trimmedReason),
    onSuccess: async () => {
      await refresh()
      onClose()
    },
  })

  return (
    <CancelReasonSheet
      title="Huỷ phiếu thu nợ"
      isPending={cancel.isPending}
      error={cancel.error}
      onConfirm={(reason) => {
        cancel.mutate(reason)
      }}
      onClose={onClose}
    >
      <p>
        Phiếu {receipt.code} ({formatMoney(receipt.amount)}) sẽ bị huỷ. Nợ của khách tăng lại và
        phiếu thu quỹ đi kèm cũng bị huỷ.
      </p>
    </CancelReasonSheet>
  )
}
