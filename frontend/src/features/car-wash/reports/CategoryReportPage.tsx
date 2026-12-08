import { useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { roundedDivision } from '../../../calculations/money'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { CategoryReport, CategoryReportRow, SoldFigures, SortDirection } from './reportsApi'
import { productReportPath, wholeCategory, type ReportContext } from './reportsPaths'
import { ReportToolbar, RevenueNote } from './ReportParts'
import { useCategoryReport } from './useReports'
import { useReportContext } from './useReportContext'
import { readSort, sortedBy, writeSort, type FigureSortKey } from './reportSort'
import { ExportButton } from '../exports/ExportButton'
import { reportExportParams, reportFilterLines } from './reportExports'
import './reports.css'

type CategorySortKey = FigureSortKey | 'name'

interface SortChoice {
  readonly key: CategorySortKey
  readonly direction: SortDirection
  readonly label: string
}

const sortKeys: readonly CategorySortKey[] = [
  'name',
  'quantity',
  'netRevenue',
  'costAmount',
  'grossProfit',
]
const defaultSort: SortChoice = {
  key: 'netRevenue',
  direction: 'DESC',
  label: 'Doanh thu cao nhất',
}
const sortChoices: readonly SortChoice[] = [
  defaultSort,
  { key: 'quantity', direction: 'DESC', label: 'Bán nhiều nhất' },
  { key: 'name', direction: 'ASC', label: 'Tên A → Z' },
]
const profitSortChoices: readonly SortChoice[] = [
  { key: 'grossProfit', direction: 'DESC', label: 'Lợi nhuận cao nhất' },
  { key: 'costAmount', direction: 'DESC', label: 'Giá vốn cao nhất' },
]

/** M15: doanh thu từng thư mục (F30), chỉ chủ tiệm. Chỉ hiện thư mục có bán trong kỳ; bấm thư mục ra M16. */
export function CategoryReportPage() {
  const { context, today, searchParams, changeParams } = useReportContext()
  const choices = context.showsProfit ? [...sortChoices, ...profitSortChoices] : sortChoices
  const requested = readSort(searchParams, sortKeys, defaultSort)
  // Thứ tự lạ trên địa chỉ trang (hoặc cột lợi nhuận đang ẩn) thì về mặc định, để ô Xếp theo luôn đúng
  const sort =
    choices.find(
      (choice) => choice.key === requested.key && choice.direction === requested.direction,
    ) ?? defaultSort
  const query = useCategoryReport(context.period)

  return (
    <div className="report-page list-page">
      {/* Tab đã nói đang xem báo cáo nào: không thêm đường dẫn "Báo cáo › Theo thư mục" (C13) */}
      <PageHeading title="Báo cáo theo thư mục" className="visually-hidden-on-desktop" />
      <ReportToolbar view="CATEGORIES" context={context} today={today} changeParams={changeParams}>
        <ExportButton
          title="Doanh thu theo thư mục"
          target={{ report: 'report-categories', params: reportExportParams(context) }}
          filterLines={reportFilterLines(context, [])}
        />
      </ReportToolbar>
      <ScreenStateView
        state={queryScreenState(query, (report) => report.rows.length === 0)}
        emptyMessage="Không có doanh thu trong thời gian này"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(report) => (
          <>
            <ReportSummary report={report} showsProfit={context.showsProfit} />
            <SortSelect
              choices={choices}
              current={sort}
              onChange={(choice) => {
                changeParams((params) => {
                  writeSort(params, choice.key, choice.direction)
                })
              }}
            />
            <CategoryRanking report={report} context={context} sort={sort} />
          </>
        )}
      </ScreenStateView>
      <RevenueNote />
    </div>
  )
}

/** Các thẻ tổng ở đầu báo cáo; chỉ cộng thư mục cha (NT15). */
function ReportSummary({ report, showsProfit }: { report: CategoryReport; showsProfit: boolean }) {
  return (
    <dl className="report-summary" aria-label="Tổng cộng">
      <div className="report-summary-card report-summary-main">
        <dt>Doanh thu thuần</dt>
        <dd>{formatMoney(report.netRevenue)}</dd>
      </div>
      <div className="report-summary-card">
        <dt>SL bán</dt>
        <dd>{formatDecimal(report.quantity)}</dd>
      </div>
      <div className="report-summary-card">
        <dt>Số thư mục</dt>
        <dd>{report.categoryCount}</dd>
      </div>
      {showsProfit && (
        <>
          <div className="report-summary-card">
            <dt>Giá vốn</dt>
            <dd>
              {formatMoney(report.costAmount)}
              {/* 6.6 quy tắc 3 */}
              {report.hasMissingCost && (
                <span className="report-missing-cost">Chưa có giá vốn</span>
              )}
            </dd>
          </div>
          <div className="report-summary-card">
            <dt>Lợi nhuận gộp</dt>
            <dd className={report.grossProfit < 0 ? 'danger-amount' : undefined}>
              {formatMoney(report.grossProfit)}
            </dd>
          </div>
        </>
      )}
    </dl>
  )
}

interface SortSelectProps {
  choices: readonly SortChoice[]
  current: SortChoice
  onChange: (choice: SortChoice) => void
}

function SortSelect({ choices, current, onChange }: SortSelectProps) {
  return (
    <label className="report-sort-field">
      <span>Xếp theo</span>
      <select
        className="text-input"
        value={choices.indexOf(current)}
        onChange={(event) => {
          const choice = choices[Number(event.target.value)]
          if (choice !== undefined) {
            onChange(choice)
          }
        }}
      >
        {choices.map((choice, index) => (
          <option key={choice.label} value={index}>
            {choice.label}
          </option>
        ))}
      </select>
    </label>
  )
}

interface CategoryRankingProps {
  report: CategoryReport
  context: ReportContext
  sort: SortChoice
}

function CategoryRanking({ report, context, sort }: CategoryRankingProps) {
  const [openIds, setOpenIds] = useState<ReadonlySet<number>>(new Set())

  function toggle(categoryId: number) {
    setOpenIds((current) => {
      const next = new Set(current)
      if (!next.delete(categoryId)) {
        next.add(categoryId)
      }
      return next
    })
  }

  return (
    <ul className="category-ranking" aria-label="Doanh thu theo thư mục">
      {sortedBy(report.rows, sort, (row) => row.name).map((row) => (
        <CategoryItem
          key={row.categoryId}
          row={row}
          totalRevenue={report.netRevenue}
          context={context}
          sort={sort}
          isOpen={openIds.has(row.categoryId)}
          onToggle={() => {
            toggle(row.categoryId)
          }}
        />
      ))}
    </ul>
  )
}

interface CategoryItemProps {
  row: CategoryReportRow
  totalRevenue: number
  context: ReportContext
  sort: SortChoice
  isOpen: boolean
  onToggle: () => void
}

/** Thư mục cha; có con thì nút mũi tên mở các con thụt vào, và dòng "Trực tiếp" nếu có bán ở cha (M15). */
function CategoryItem({ row, totalRevenue, context, sort, isOpen, onToggle }: CategoryItemProps) {
  const hasChildren = row.children.length > 0
  return (
    <li className="category-rank">
      <div className="category-rank-main">
        {/* Thư mục không có con vẫn giữ chỗ nút mở để tên các thư mục thẳng hàng */}
        {!hasChildren && <span className="report-expand-space" aria-hidden="true" />}
        {hasChildren && (
          <button
            type="button"
            className="report-expand"
            aria-expanded={isOpen}
            aria-label={`${isOpen ? 'Thu gọn' : 'Mở'} thư mục con của ${row.name}`}
            onClick={onToggle}
          >
            <StrokeIcon>
              <path d="M9 6l6 6-6 6" />
            </StrokeIcon>
          </button>
        )}
        <CategoryFigures
          figures={row}
          totalRevenue={totalRevenue}
          showsProfit={context.showsProfit}
          name={
            <Link to={productReportPath({ ...context, ...wholeCategory(row.categoryId) })}>
              {row.name}&nbsp;›
            </Link>
          }
        />
      </div>
      {isOpen && (
        <ul className="category-rank-children" aria-label={`Thư mục con của ${row.name}`}>
          {sortedBy(row.children, sort, (child) => child.name).map((child) => (
            <li key={child.isDirect ? 'direct' : child.categoryId} className="category-rank-main">
              <CategoryFigures
                figures={child}
                totalRevenue={totalRevenue}
                showsProfit={context.showsProfit}
                name={
                  // Bán trực tiếp ở cha không có màn riêng: M16 của cha đã gồm phần này
                  child.isDirect ? (
                    <span>Trực tiếp</span>
                  ) : (
                    <Link
                      to={productReportPath({
                        ...context,
                        categoryId: child.categoryId,
                        parentCategoryId: row.categoryId,
                      })}
                    >
                      {child.name}&nbsp;›
                    </Link>
                  )
                }
              />
            </li>
          ))}
        </ul>
      )}
    </li>
  )
}

interface CategoryFiguresProps {
  name: ReactNode
  figures: SoldFigures
  totalRevenue: number
  showsProfit: boolean
}

/** Tên và doanh thu một dòng, thanh tỉ lệ trên tổng doanh thu, rồi SL bán; bật lợi nhuận thì thêm giá vốn, lợi nhuận gộp. */
function CategoryFigures({ name, figures, totalRevenue, showsProfit }: CategoryFiguresProps) {
  const share = revenueSharePercent(figures.netRevenue, totalRevenue)
  return (
    <div className="category-rank-body">
      <div className="category-rank-line">
        <span className="category-rank-name">{name}</span>
        <span className="category-rank-amount">{formatMoney(figures.netRevenue)}</span>
      </div>
      {share !== null && <ShareBar percent={share} />}
      <div className="category-rank-meta">
        <span>SL bán {formatDecimal(figures.quantity)}</span>
        {share !== null && <span>{share}% doanh thu</span>}
        {showsProfit && (
          <>
            <span>
              Giá vốn {formatMoney(figures.costAmount)}
              {/* 6.6 quy tắc 3 */}
              {figures.hasMissingCost && (
                <span className="report-missing-cost">Chưa có giá vốn</span>
              )}
            </span>
            {/* Lỗ thì chữ đỏ để không đọc nhầm là lãi */}
            <span className={figures.grossProfit < 0 ? 'danger-amount' : undefined}>
              Lợi nhuận gộp {formatMoney(figures.grossProfit)}
            </span>
          </>
        )}
      </div>
    </div>
  )
}

/** Vẽ bằng SVG vì CSP chặn thuộc tính style nội tuyến; chữ % đã nói đủ nên thanh chỉ để nhìn. */
function ShareBar({ percent }: { percent: number }) {
  return (
    <svg className="category-share-bar" aria-hidden="true" focusable="false">
      <rect className="category-share-track" width="100%" height="100%" rx="3" />
      <rect className="category-share-fill" width={`${String(percent)}%`} height="100%" rx="3" />
    </svg>
  )
}

/** Phần trăm doanh thu (làm tròn số nguyên) để vẽ thanh; tổng không dương thì không có tỉ lệ. */
function revenueSharePercent(part: number, total: number): number | null {
  if (total <= 0) {
    return null
  }
  const percent = Number(roundedDivision(BigInt(Math.max(part, 0)) * 100n, BigInt(total)))
  return Math.min(percent, 100)
}
