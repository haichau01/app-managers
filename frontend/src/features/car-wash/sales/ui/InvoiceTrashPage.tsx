import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { formatDateTime } from '../../../../shared/format/dateTime'
import { formatMoney } from '../../../../shared/format/money'
import { PageHeader } from '../../../../shared/PageHeader'
import { RestoreButton } from '../../../../shared/RestoreButton'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { invoiceTrashQueryKey, salesApi, type DeletedInvoice } from '../salesApi'
import { ordersPath } from '../salesPaths'
import { useRefreshSales } from './salesQueries'
import './orders.css'

/** M28: hoá đơn đã xoá còn khôi phục được (F54). */
export function InvoiceTrashPage() {
  const refreshSales = useRefreshSales()
  const [notice, setNotice] = useState('')
  const query = useQuery({
    queryKey: invoiceTrashQueryKey,
    queryFn: ({ signal }) => salesApi.listTrash(signal),
  })

  return (
    <div className="order-detail-page">
      <PageHeader
        title="Thùng rác"
        back={{ to: `${ordersPath}?tab=CANCELLED`, label: 'Đơn hàng' }}
      />
      <p className="note">Hoá đơn đã xoá nằm đây 30 ngày. Quá hạn thì không khôi phục được nữa.</p>
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (invoices) => invoices.length === 0)}
        emptyMessage="Thùng rác trống"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(invoices) => (
          <ul className="invoice-trash">
            {invoices.map((invoice) => (
              <li key={invoice.id}>
                <DeletedInvoiceCard
                  invoice={invoice}
                  onRestored={async () => {
                    setNotice(`Đã khôi phục ${invoice.invoiceCode}.`)
                    await refreshSales()
                  }}
                />
              </li>
            ))}
          </ul>
        )}
      </ScreenStateView>
    </div>
  )
}

interface DeletedInvoiceCardProps {
  invoice: DeletedInvoice
  onRestored: () => Promise<void>
}

function DeletedInvoiceCard({ invoice, onRestored }: DeletedInvoiceCardProps) {
  const buyer = [invoice.licensePlate, invoice.customerName].filter((text) => text !== null)

  return (
    <article className="invoice-trash-card" aria-label={invoice.invoiceCode}>
      <p>
        <strong>{invoice.invoiceCode}</strong> · {formatMoney(invoice.amountDue)}
        {buyer.length > 0 && ` · ${buyer.join(' · ')}`}
      </p>
      <p className="note">
        Bán lúc {formatDateTime(invoice.completedAt)}. {invoice.deletedByName} xoá lúc{' '}
        {formatDateTime(invoice.deletedAt)}. Khôi phục được đến{' '}
        {formatDateTime(invoice.restorableUntil)}.
      </p>
      <RestoreButton
        name={invoice.invoiceCode}
        restore={() => salesApi.restoreInvoice(invoice.id)}
        errorMessageOf={errorMessageOf}
        onRestored={onRestored}
      />
    </article>
  )
}
