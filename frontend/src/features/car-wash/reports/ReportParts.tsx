import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PeriodPicker } from '../../../shared/period/PeriodPicker'
import { periodLabel, writePeriodParams, type Period } from '../../../shared/period/period'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import type { SoldFigures, SortDirection } from './reportsApi'
import {
  categoryReportPath,
  expenseReportPath,
  productReportPath,
  reportParams,
  wholeCategory,
  type ReportContext,
} from './reportsPaths'

type ReportView = 'CATEGORIES' | 'PRODUCTS' | 'EXPENSES'

interface ReportToolbarProps {
  view: ReportView
  context: ReportContext
  today: string
  changeParams: (change: (params: URLSearchParams) => void) => void
  /** Bộ lọc riêng của màn, như danh mục và ô tìm của M16. */
  children?: ReactNode
}

/**
 * Chuyển Theo danh mục / Theo hàng hoá → thời gian → Hiện lợi nhuận (M15, M16). Không cần mạng để chọn (M18).
 * Máy tính: cột lọc bên trái (D15).
 */
export function ReportToolbar({
  view,
  context,
  today,
  changeParams,
  children,
}: ReportToolbarProps) {
  return (
    <div className="report-toolbar">
      <ReportNav view={view} context={context} />
      <ReportPeriodAndProfit context={context} today={today} changeParams={changeParams} />
      {children}
    </div>
  )
}

/** "Doanh thu thuần · Hôm nay..."; điện thoại bỏ phần thời gian vì nút chọn thời gian ở ngay trên. */
export function TotalTitle({ label, period }: { label: string; period: Period }) {
  return (
    <>
      {label}
      <span className="wide-only"> · {periodLabel(period)}</span>
    </>
  )
}

/** Chuyển giữa M15, M16, M27, giữ thời gian đang xem. */
export function ReportNav({ view, context }: { view: ReportView; context: ReportContext }) {
  // Điện thoại ghi ngắn để ba nút nằm trên một dòng
  const isDesktop = useIsDesktop()
  const links = [
    {
      view: 'CATEGORIES',
      label: isDesktop ? 'Theo danh mục' : 'Danh mục',
      to: categoryReportPath(context),
    },
    {
      view: 'PRODUCTS',
      label: isDesktop ? 'Theo hàng hoá' : 'Hàng hoá',
      to: productReportPath({ ...context, ...wholeCategory(null) }),
    },
    { view: 'EXPENSES', label: 'Khoản chi', to: expenseReportPath(context) },
  ] as const
  return (
    <nav className="filter-buttons filter-segments" aria-label="Loại báo cáo">
      {links.map((link) => (
        <Link
          key={link.view}
          className="filter-button"
          aria-current={link.view === view ? 'page' : undefined}
          to={link.to}
        >
          {link.label}
        </Link>
      ))}
    </nav>
  )
}

/** Thời gian và công tắc Hiện lợi nhuận, dùng chung M15–M17 (công tắc mặc định tắt). */
export function ReportPeriodAndProfit({
  context,
  today,
  changeParams,
}: Omit<ReportToolbarProps, 'view' | 'children'>) {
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
      <label className="switch report-profit">
        Hiện lợi nhuận
        <input
          type="checkbox"
          checked={context.showsProfit}
          onChange={(event) => {
            const isOn = event.target.checked
            changeParams((params) => {
              if (isOn) {
                params.set(reportParams.showProfit, '1')
                return
              }
              params.delete(reportParams.showProfit)
            })
          }}
        />
      </label>
    </div>
  )
}

export interface Crumb {
  readonly label: string
  readonly to: string
}

/** Máy tính: các cấp trên của M17, chữ liên kết phía trên tiêu đề; tiêu đề đã ghi cấp đang xem nên không lặp (1.40). */
export function ReportBreadcrumb({ crumbs }: { crumbs: readonly Crumb[] }) {
  return (
    <nav aria-label="Đường dẫn" className="report-breadcrumb">
      <ol>
        {crumbs.map((crumb) => (
          <li key={crumb.label}>
            <Link to={crumb.to}>{crumb.label}</Link>
          </li>
        ))}
      </ol>
    </nav>
  )
}

interface ReportTotalCardProps {
  /** "Doanh thu thuần · Hôm nay 18/12/2026", hoặc "Tổng theo bộ lọc" khi đang tìm. */
  title: ReactNode
  countLabel: string
  count: number
  figures: SoldFigures
  showsProfit: boolean
}

/** Thẻ tổng của M15, M16 thay dòng tổng đầu bảng (1.40). Không hiện SL vì cộng khác đơn vị (6.1 quy tắc 20). */
export function ReportTotalCard({
  title,
  countLabel,
  count,
  figures,
  showsProfit,
}: ReportTotalCardProps) {
  return (
    <dl className="report-total-card">
      <div className="report-total-main">
        <dt>{title}</dt>
        <dd>{formatMoney(figures.netRevenue)}</dd>
      </div>
      <div>
        <dt>{countLabel}</dt>
        <dd>{count}</dd>
      </div>
      {showsProfit && <ProfitTotals figures={figures} />}
    </dl>
  )
}

/** Giá vốn, lợi nhuận gộp trong thẻ tổng (M15–M17). */
export function ProfitTotals({ figures }: { figures: Omit<SoldFigures, 'quantity'> }) {
  return (
    <>
      <div>
        <dt>Giá vốn</dt>
        <dd>
          {formatMoney(figures.costAmount)}
          {figures.hasMissingCost && <span className="report-missing-cost">Chưa có giá vốn</span>}
        </dd>
      </div>
      <div>
        <dt>Lợi nhuận gộp</dt>
        <dd className={figures.grossProfit < 0 ? 'danger-amount' : undefined}>
          {formatMoney(figures.grossProfit)}
        </dd>
      </div>
    </>
  )
}

/** Điện thoại: giá vốn, lợi nhuận của một dòng, ghi nhỏ dưới doanh thu (M15–M17). */
export function ProfitNote({ figures }: { figures: Omit<SoldFigures, 'quantity'> }) {
  return (
    <span className="note">
      Giá vốn {formatMoney(figures.costAmount)}
      {figures.hasMissingCost && ' (chưa có giá vốn)'} · Lợi nhuận{' '}
      <span className={figures.grossProfit < 0 ? 'danger-amount' : undefined}>
        {formatMoney(figures.grossProfit)}
      </span>
    </span>
  )
}

interface SortSelectProps<TKey extends string> {
  options: readonly { key: TKey; direction: SortDirection; label: string }[]
  current: { key: TKey; direction: SortDirection }
  onSort: (key: TKey, direction: SortDirection) => void
}

/** Điện thoại: ô chọn cách sắp xếp thay cho tiêu đề cột (M15, M16; 1.40). */
export function SortSelect<TKey extends string>({
  options,
  current,
  onSort,
}: SortSelectProps<TKey>) {
  const selected = options.findIndex(
    (option) => option.key === current.key && option.direction === current.direction,
  )
  return (
    <select
      className="text-input report-sort-select"
      aria-label="Sắp xếp"
      value={selected}
      onChange={(event) => {
        const option = options[Number(event.target.value)]
        if (option) {
          onSort(option.key, option.direction)
        }
      }}
    >
      {/* Mở bằng liên kết đang xếp theo cột chỉ có trên máy tính */}
      {selected === -1 && <option value={-1}>Cách khác</option>}
      {options.map((option, index) => (
        <option key={option.label} value={index}>
          {option.label}
        </option>
      ))}
    </select>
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

/** Dấu › cuối dòng: cả dòng bấm được (M15, M17). Chỉ để nhìn. */
export function ChevronCell() {
  return (
    <td className="report-chevron" aria-hidden="true">
      ›
    </td>
  )
}
