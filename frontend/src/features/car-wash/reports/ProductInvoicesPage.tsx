import { Link, useParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { PagedListFooter } from '../../../shared/PagedListFooter'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { orderDetailPath } from '../sales/salesPaths'
import type {
  ProductInvoiceFilter,
  ProductInvoicePage,
  ProductInvoiceRow,
  ProductInvoiceSort,
  ProductInvoiceTotals,
  SortDirection,
} from './reportsApi'
import {
  categoryQuery,
  categoryReportPath,
  productReportPath,
  type ReportContext,
} from './reportsPaths'
import {
  ProfitCells,
  ReportBreadcrumb,
  ReportPeriodAndProfit,
  RevenueNote,
  SortHeader,
} from './ReportParts'
import { useProductInvoices } from './useReports'
import { useReportContext } from './useReportContext'
import { readSort, writeSort } from './reportSort'
import { ExportButton } from '../exports/ExportButton'
import { reportExportParams, reportFilterLines } from './reportExports'
import './reports.css'

const sortKeys: readonly ProductInvoiceSort[] = [
  'COMPLETED_AT',
  'QUANTITY',
  'LIST_AMOUNT',
  'NET_REVENUE',
  'DIFFERENCE',
  'COST_AMOUNT',
  'GROSS_PROFIT',
]
// Mặc định mới nhất trước (M17)
const defaultSort = { key: 'COMPLETED_AT', direction: 'DESC' } as const

interface Sort {
  readonly key: ProductInvoiceSort
  readonly direction: SortDirection
}

/**
 * M17: hoá đơn chứa một hàng hoá (F32), chỉ chủ tiệm. Chỉ phần tiền của hàng đang xem; đi qua thư mục nào thì chỉ lấy lần
 * bán thuộc thư mục đó lúc bán (4.5). Tổng là của mọi trang.
 */
export function ProductInvoicesPage() {
  const productId = Number(useParams().productId)
  const { context, today, searchParams, changeParams } = useReportContext()
  const sort = readSort(searchParams, sortKeys, defaultSort)
  const filter: ProductInvoiceFilter = {
    productId,
    from: context.period.from,
    to: context.period.to,
    categoryId: context.categoryId,
    parentCategoryId: context.parentCategoryId,
    sort: sort.key,
    direction: sort.direction,
  }
  const list = useProductInvoices(filter)
  const header = list.firstPage

  return (
    <div className="report-page list-page">
      <PageHeading
        title={header?.productName ?? 'Hoá đơn chứa hàng hoá'}
        className="visually-hidden-on-desktop"
      />
      {header && <Breadcrumb header={header} context={context} />}
      <ReportPeriodAndProfit context={context} today={today} changeParams={changeParams}>
        <ExportButton
          title="Hoá đơn chứa một hàng hoá"
          target={{
            report: `report-products/${String(productId)}/invoices`,
            params: invoiceExportParams(context, sort),
          }}
          filterLines={reportFilterLines(context, invoiceFilterLines(header))}
        />
      </ReportPeriodAndProfit>
      {header && (
        <TotalsView
          totals={header.totals}
          showsProfit={context.showsProfit}
          isDesktop={list.isDesktop}
        />
      )}
      <ScreenStateView
        state={list.state}
        emptyMessage="Không có hoá đơn trong thời gian này"
        onRetry={list.retry}
      >
        {(items) =>
          list.isDesktop ? (
            <InvoiceTable
              items={items}
              totals={header?.totals}
              showsProfit={context.showsProfit}
              sort={sort}
              listRef={list.listRef}
              onSort={(key, direction) => {
                changeParams((params) => {
                  writeSort(params, key, direction)
                })
              }}
            />
          ) : (
            <InvoiceCards items={items} showsProfit={context.showsProfit} listRef={list.listRef} />
          )
        }
      </ScreenStateView>
      <PagedListFooter list={list} itemName="hoá đơn" />
      <RevenueNote />
    </div>
  )
}

function Breadcrumb({ header, context }: { header: ProductInvoicePage; context: ReportContext }) {
  const level2Label = context.categoryId === null ? 'Tất cả hàng hoá' : (header.categoryName ?? '…')
  return (
    <ReportBreadcrumb
      crumbs={[
        { label: 'Báo cáo', to: categoryReportPath(context) },
        { label: level2Label, to: productReportPath(context) },
        { label: header.productName },
      ]}
    />
  )
}

/** Điện thoại: tổng ở trên các thẻ (M17); máy tính có dòng tổng trong bảng. */
function TotalsView({
  totals,
  showsProfit,
  isDesktop,
}: {
  totals: ProductInvoiceTotals
  showsProfit: boolean
  isDesktop: boolean
}) {
  if (isDesktop) {
    return null
  }
  return (
    <dl className="report-totals">
      <div>
        <dt>Tổng</dt>
        <dd>
          {totals.invoiceCount} hoá đơn · SL {formatDecimal(totals.quantity)}
        </dd>
      </div>
      <div>
        <dt>Doanh thu thuần</dt>
        <dd className="amount">{formatMoney(totals.netRevenue)}</dd>
      </div>
      <div>
        <dt>Niêm yết</dt>
        <dd className="amount">{formatMoney(totals.listAmount)}</dd>
      </div>
      <div>
        <dt>Chênh lệch</dt>
        <dd className="amount">{formatMoney(totals.difference)}</dd>
      </div>
      {showsProfit && (
        <>
          <div>
            <dt>Giá vốn</dt>
            <dd className="amount">{formatMoney(totals.costAmount)}</dd>
          </div>
          <div>
            <dt>Lợi nhuận gộp</dt>
            <dd className={totals.grossProfit < 0 ? 'amount danger-amount' : 'amount'}>
              {formatMoney(totals.grossProfit)}
            </dd>
          </div>
        </>
      )}
    </dl>
  )
}

interface InvoiceTableProps {
  items: readonly ProductInvoiceRow[]
  totals: ProductInvoiceTotals | undefined
  showsProfit: boolean
  sort: Sort
  listRef: (list: HTMLElement | null) => void
  onSort: (key: ProductInvoiceSort, direction: SortDirection) => void
}

function InvoiceTable({ items, totals, showsProfit, sort, listRef, onSort }: InvoiceTableProps) {
  const headerProps = { current: sort, onSort }
  return (
    <table className="report-table">
      <thead>
        <tr>
          <th scope="col">Mã HĐ</th>
          <SortHeader sortKey="COMPLETED_AT" label="Thời gian" isNumber={false} {...headerProps} />
          <SortHeader sortKey="QUANTITY" label="SL" {...headerProps} />
          <SortHeader sortKey="LIST_AMOUNT" label="Niêm yết" {...headerProps} />
          <SortHeader sortKey="NET_REVENUE" label="DT thuần" {...headerProps} />
          <SortHeader sortKey="DIFFERENCE" label="Chênh lệch" {...headerProps} />
          {showsProfit && (
            <>
              <SortHeader sortKey="COST_AMOUNT" label="Giá vốn" {...headerProps} />
              <SortHeader sortKey="GROSS_PROFIT" label="Lợi nhuận gộp" {...headerProps} />
            </>
          )}
        </tr>
        {totals && (
          <tr className="report-total">
            <th scope="row">Tổng: {totals.invoiceCount}</th>
            <td />
            <InvoiceAmountCells row={totals} showsProfit={showsProfit} />
          </tr>
        )}
      </thead>
      <tbody ref={listRef}>
        {items.map((item) => (
          <tr key={item.orderId}>
            <th scope="row">
              <Link to={orderDetailPath(item.orderId)}>{item.invoiceCode} ›</Link>
            </th>
            <td>{formatDateTime(item.completedAt)}</td>
            <InvoiceAmountCells row={item} showsProfit={showsProfit} />
          </tr>
        ))}
      </tbody>
    </table>
  )
}

function InvoiceAmountCells({
  row,
  showsProfit,
}: {
  row: ProductInvoiceTotals | ProductInvoiceRow
  showsProfit: boolean
}) {
  return (
    <>
      <td className="report-number">{formatDecimal(row.quantity)}</td>
      <td className="report-number">{formatMoney(row.listAmount)}</td>
      <td className="report-number">{formatMoney(row.netRevenue)}</td>
      <td className="report-number">{formatMoney(row.difference)}</td>
      {showsProfit && <ProfitCells figures={row} />}
    </>
  )
}

/** Điện thoại: mỗi hoá đơn là một thẻ (M17). */
function InvoiceCards({
  items,
  showsProfit,
  listRef,
}: {
  items: readonly ProductInvoiceRow[]
  showsProfit: boolean
  listRef: (list: HTMLElement | null) => void
}) {
  return (
    <ul ref={listRef} className="report-cards">
      {items.map((item) => (
        <li key={item.orderId}>
          <Link className="report-card" to={orderDetailPath(item.orderId)}>
            <span className="report-card-line">
              <strong>{item.invoiceCode} ›</strong>
              <span>{formatDateTime(item.completedAt)}</span>
            </span>
            <span className="report-card-line">
              <span>SL {formatDecimal(item.quantity)}</span>
              <span className="amount">{formatMoney(item.netRevenue)}</span>
            </span>
            <span className="note">
              Niêm yết {formatMoney(item.listAmount)} · Lệch {formatMoney(item.difference)}
            </span>
            {showsProfit && (
              <span className="note">
                Giá vốn {formatMoney(item.costAmount)}
                {item.hasMissingCost && ' (chưa có giá vốn)'} · Lợi nhuận{' '}
                {formatMoney(item.grossProfit)}
              </span>
            )}
          </Link>
        </li>
      ))}
    </ul>
  )
}

function invoiceExportParams(context: ReportContext, sort: Sort): Record<string, string> {
  return {
    ...reportExportParams(context),
    ...categoryQuery(context),
    sort: sort.key,
    direction: sort.direction,
  }
}

function invoiceFilterLines(header: ProductInvoicePage | undefined): string[] {
  if (!header) {
    return []
  }
  const lines = [`Hàng hoá: ${header.productName}`]
  if (header.categoryName) {
    lines.push(`Thư mục: ${header.categoryName}`)
  }
  return lines
}
