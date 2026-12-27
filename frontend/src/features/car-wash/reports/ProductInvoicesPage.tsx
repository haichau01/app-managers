import { Link, useParams } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PageHeader } from '../../../shared/PageHeader'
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
  ChevronCell,
  ProfitCells,
  ProfitNote,
  ProfitTotals,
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
 * M17: hoá đơn chứa một hàng hoá (F32), chỉ chủ tiệm. Chỉ phần tiền của hàng đang xem; đi qua danh mục nào thì chỉ lấy lần
 * bán thuộc danh mục đó lúc bán (4.5). Tổng là của mọi trang.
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
  const parentLabel =
    context.categoryId === null ? 'Tất cả hàng hoá' : (header?.categoryName ?? 'Hàng hoá')

  return (
    <div className="report-page">
      <div className="report-head">
        {list.isDesktop && header && (
          <ReportBreadcrumb
            crumbs={[
              { label: 'Báo cáo', to: categoryReportPath(context) },
              { label: parentLabel, to: productReportPath(context) },
            ]}
          />
        )}
        <PageHeader
          title={header?.productName ?? 'Hoá đơn chứa hàng hoá'}
          back={{ to: productReportPath(context), label: parentLabel, isPhoneOnly: true }}
          note={
            header && (
              <>
                <span className="narrow-only">Báo cáo › {parentLabel} · </span>
                {header.productCode}
              </>
            )
          }
          actions={
            <ExportButton
              title="Hoá đơn chứa một hàng hoá"
              target={{
                report: `report-products/${String(productId)}/invoices`,
                params: invoiceExportParams(context, sort),
              }}
              filterLines={reportFilterLines(context, invoiceFilterLines(header))}
            />
          }
        />
      </div>
      <div className="report-toolbar">
        <ReportPeriodAndProfit context={context} today={today} changeParams={changeParams} />
      </div>
      <div className="report-main">
        {header && <TotalsView totals={header.totals} showsProfit={context.showsProfit} />}
        <ScreenStateView
          state={list.state}
          emptyMessage="Không có hoá đơn trong thời gian này"
          onRetry={list.retry}
        >
          {(items) =>
            list.isDesktop ? (
              <InvoiceTable
                items={items}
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
              <InvoiceCards
                items={items}
                showsProfit={context.showsProfit}
                listRef={list.listRef}
              />
            )
          }
        </ScreenStateView>
        <PagedListFooter list={list} itemName="hoá đơn" />
        <RevenueNote />
      </div>
    </div>
  )
}

/** Thẻ tổng của mọi trang: doanh thu thuần kèm số hoá đơn, SL; niêm yết; chênh lệch (M17, 1.40). */
function TotalsView({
  totals,
  showsProfit,
}: {
  totals: ProductInvoiceTotals
  showsProfit: boolean
}) {
  return (
    <dl className="report-total-card report-invoice-totals">
      <div className="report-total-main">
        <dt>
          Doanh thu thuần · {totals.invoiceCount} hoá đơn · SL {formatDecimal(totals.quantity)}
        </dt>
        <dd>{formatMoney(totals.netRevenue)}</dd>
      </div>
      <div>
        <dt>Niêm yết</dt>
        <dd>{formatMoney(totals.listAmount)}</dd>
      </div>
      <div className={totals.difference === 0 ? undefined : 'report-difference'}>
        <dt>Chênh lệch</dt>
        <dd>{differenceText(totals.difference)}</dd>
      </div>
      {showsProfit && <ProfitTotals figures={totals} />}
    </dl>
  )
}

/** Không lệch giá thì "—" để dòng có lệch nổi hơn (1.40). */
function differenceText(difference: number): string {
  return difference === 0 ? '—' : formatMoney(difference)
}

interface InvoiceTableProps {
  items: readonly ProductInvoiceRow[]
  showsProfit: boolean
  sort: Sort
  listRef: (list: HTMLElement | null) => void
  onSort: (key: ProductInvoiceSort, direction: SortDirection) => void
}

function InvoiceTable({ items, showsProfit, sort, listRef, onSort }: InvoiceTableProps) {
  const headerProps = { current: sort, onSort }
  return (
    <div className="report-table-scroll">
      <table className="report-table">
        <thead>
          <tr>
            <th scope="col">Mã HĐ</th>
            <SortHeader
              sortKey="COMPLETED_AT"
              label="Thời gian"
              isNumber={false}
              {...headerProps}
            />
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
            <td />
          </tr>
        </thead>
        <tbody ref={listRef}>
          {items.map((item) => (
            <tr key={item.orderId}>
              <th scope="row">
                <Link to={orderDetailPath(item.orderId)}>{item.invoiceCode}</Link>
              </th>
              <td>{formatDateTime(item.completedAt)}</td>
              <InvoiceAmountCells row={item} showsProfit={showsProfit} />
              <ChevronCell />
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function InvoiceAmountCells({
  row,
  showsProfit,
}: {
  row: ProductInvoiceRow
  showsProfit: boolean
}) {
  return (
    <>
      <td className="report-number">{formatDecimal(row.quantity)}</td>
      <td className="report-number">{formatMoney(row.listAmount)}</td>
      <td className="report-number">{formatMoney(row.netRevenue)}</td>
      <td className="report-number">{differenceText(row.difference)}</td>
      {showsProfit && <ProfitCells figures={row} />}
    </>
  )
}

/** Điện thoại: mỗi hoá đơn là một dòng trong cùng một khung (M17, 1.40). */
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
    <ul ref={listRef} className="card-rows">
      {items.map((item) => (
        <li key={item.orderId}>
          <Link className="sold-item" to={orderDetailPath(item.orderId)}>
            <span className="report-row-line">
              <strong className="report-invoice-code">{item.invoiceCode}</strong>
              <strong className="amount">{formatMoney(item.netRevenue)}</strong>
            </span>
            <span className="note">
              {formatDateTime(item.completedAt)} · SL {formatDecimal(item.quantity)}
            </span>
            <span className="note">
              {item.difference === 0
                ? 'Đúng giá niêm yết'
                : `Niêm yết ${formatMoney(item.listAmount)} · Lệch ${formatMoney(item.difference)}`}
            </span>
            {showsProfit && <ProfitNote figures={item} />}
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
    lines.push(`Danh mục: ${header.categoryName}`)
  }
  return lines
}
