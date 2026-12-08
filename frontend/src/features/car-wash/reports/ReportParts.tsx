import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import { writePeriodParams } from '../../../shared/period/period'
import type { SoldFigures, SortDirection } from './reportsApi'
import {
  categoryReportPath,
  productReportPath,
  reportParams,
  wholeCategory,
  type ReportContext,
} from './reportsPaths'

type ReportView = 'CATEGORIES' | 'PRODUCTS'

interface ReportToolbarProps {
  view: ReportView
  context: ReportContext
  today: string
  changeParams: (change: (params: URLSearchParams) => void) => void
  /** Nút Xuất của màn (M19). */
  children?: ReactNode
}

/** Chuyển Theo danh mục / Theo hàng hoá → thời gian → Hiện lợi nhuận (M15, M16). Không cần mạng để chọn (M18). */
export function ReportToolbar({
  view,
  context,
  today,
  changeParams,
  children,
}: ReportToolbarProps) {
  return (
    <div className="report-toolbar">
      <nav className="filter-buttons filter-segments" aria-label="Loại báo cáo">
        <Link
          className="filter-button"
          aria-current={view === 'CATEGORIES' ? 'page' : undefined}
          to={categoryReportPath(context)}
        >
          Theo danh mục
        </Link>
        <Link
          className="filter-button"
          aria-current={view === 'PRODUCTS' ? 'page' : undefined}
          to={productReportPath({ ...context, ...wholeCategory(null) })}
        >
          Theo hàng hoá
        </Link>
      </nav>
      <ReportPeriodAndProfit context={context} today={today} changeParams={changeParams}>
        {children}
      </ReportPeriodAndProfit>
    </div>
  )
}

/** Thời gian và công tắc Hiện lợi nhuận, dùng chung M15–M17 (công tắc mặc định tắt). */
export function ReportPeriodAndProfit({
  context,
  today,
  changeParams,
  children,
}: Omit<ReportToolbarProps, 'view'>) {
  return (
    <div className="report-period">
      <PeriodPicker
        period={context.period}
        today={today}
        onChange={(next) => {
          changeParams((params) => {
            writePeriodParams(params, next)
          })
        }}
      />
      <button
        type="button"
        className="filter-button"
        aria-pressed={context.showsProfit}
        onClick={() => {
          changeParams((params) => {
            if (context.showsProfit) {
              params.delete(reportParams.showProfit)
              return
            }
            params.set(reportParams.showProfit, '1')
          })
        }}
      >
        Hiện lợi nhuận
      </button>
      {children}
    </div>
  )
}

export interface Crumb {
  readonly label: string
  /** Trống ở cấp đang xem. */
  readonly to?: string
}

/** Đường dẫn Báo cáo > Nhớt > Nhớt (lít); bấm để lên cấp trên mà giữ kỳ (4.5). */
export function ReportBreadcrumb({ crumbs }: { crumbs: readonly Crumb[] }) {
  return (
    <nav aria-label="Đường dẫn" className="report-breadcrumb">
      <ol>
        {crumbs.map((crumb) => (
          <li key={crumb.label}>
            {crumb.to === undefined ? (
              <span aria-current="page">{crumb.label}</span>
            ) : (
              <Link to={crumb.to}>{crumb.label}</Link>
            )}
          </li>
        ))}
      </ol>
    </nav>
  )
}

interface SortHeaderProps<TKey extends string> {
  sortKey: TKey
  label: string
  current: { key: TKey; direction: SortDirection }
  onSort: (key: TKey, direction: SortDirection) => void
  isNumber?: boolean
  /** Nút đứng trước tên cột trong cùng ô, như nút Mở tất cả của M15. */
  leading?: ReactNode
}

/** Tiêu đề cột bấm để sắp xếp; bấm lần nữa thì đổi chiều. Cột số mặc định lớn trước. */
export function SortHeader<TKey extends string>({
  sortKey,
  label,
  current,
  onSort,
  isNumber = true,
  leading,
}: SortHeaderProps<TKey>) {
  const isActive = current.key === sortKey
  const sortButton = (
    <button
      type="button"
      className="report-sort"
      onClick={() => {
        onSort(sortKey, nextDirectionOf(isActive, current.direction, isNumber))
      }}
    >
      {label}
      <span aria-hidden="true">{isActive ? arrowOf[current.direction] : ''}</span>
    </button>
  )

  return (
    <th
      scope="col"
      aria-sort={isActive ? ariaSortOf[current.direction] : 'none'}
      className={isNumber ? 'report-number' : undefined}
    >
      {leading === undefined ? (
        sortButton
      ) : (
        <span className="report-sort-with-leading">
          {leading}
          {sortButton}
        </span>
      )}
    </th>
  )
}

const ariaSortOf = { ASC: 'ascending', DESC: 'descending' } as const
const arrowOf = { ASC: ' ▴', DESC: ' ▾' } as const

function nextDirectionOf(
  isActive: boolean,
  current: SortDirection,
  isNumber: boolean,
): SortDirection {
  if (!isActive) {
    return isNumber ? 'DESC' : 'ASC'
  }
  return current === 'ASC' ? 'DESC' : 'ASC'
}

/** Ô SL bán, doanh thu thuần; bật lợi nhuận thì thêm giá vốn, lợi nhuận gộp (M15–M17). */
export function FigureCells({
  figures,
  showsProfit,
}: {
  figures: SoldFigures
  showsProfit: boolean
}) {
  return (
    <>
      <td className="report-number">{formatDecimal(figures.quantity)}</td>
      <td className="report-number">{formatMoney(figures.netRevenue)}</td>
      {showsProfit && <ProfitCells figures={figures} />}
    </>
  )
}

export function ProfitCells({ figures }: { figures: Omit<SoldFigures, 'quantity'> }) {
  return (
    <>
      <td className="report-number">
        {formatMoney(figures.costAmount)}
        {/* 6.6 quy tắc 3 */}
        {figures.hasMissingCost && <span className="report-missing-cost">Chưa có giá vốn</span>}
      </td>
      {/* Lỗ thì chữ đỏ để không đọc nhầm là lãi */}
      <td className={figures.grossProfit < 0 ? 'report-number danger-amount' : 'report-number'}>
        {formatMoney(figures.grossProfit)}
      </td>
    </>
  )
}

/** Câu dưới bảng doanh thu (10.1). */
export function RevenueNote() {
  return <p className="note">Đã phân bổ giảm giá cả đơn. Không gồm hoá đơn đã huỷ.</p>
}
