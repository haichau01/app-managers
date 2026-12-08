import { useState } from 'react'
import { Link } from 'react-router'
import { roundedDivision } from '../../../calculations/money'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { CategoryReport, CategoryReportRow, SoldFigures } from './reportsApi'
import { productReportPath, wholeCategory, type ReportContext } from './reportsPaths'
import { ProfitCells, ReportToolbar, RevenueNote, SortHeader } from './ReportParts'
import { useCategoryReport } from './useReports'
import { useReportContext } from './useReportContext'
import { readSort, sortedBy, writeSort, type FigureSortKey } from './reportSort'
import { ExportButton } from '../exports/ExportButton'
import { reportExportParams, reportFilterLines } from './reportExports'
import './reports.css'

type CategorySortKey = FigureSortKey | 'name'

const sortKeys: readonly CategorySortKey[] = [
  'name',
  'quantity',
  'netRevenue',
  'costAmount',
  'grossProfit',
]
const defaultSort = { key: 'netRevenue', direction: 'DESC' } as const

/** M15: doanh thu từng danh mục (F30), chỉ chủ tiệm. Chỉ hiện danh mục có bán trong kỳ; bấm danh mục ra M16. */
export function CategoryReportPage() {
  const { context, today, searchParams, changeParams } = useReportContext()
  const sort = readSort(searchParams, sortKeys, defaultSort)
  const query = useCategoryReport(context.period)

  return (
    <div className="report-page list-page">
      {/* Tab đã nói đang xem báo cáo nào: không thêm đường dẫn "Báo cáo › Theo danh mục" (C13) */}
      <PageHeading title="Báo cáo theo danh mục" className="visually-hidden-on-desktop" />
      <ReportToolbar view="CATEGORIES" context={context} today={today} changeParams={changeParams}>
        <ExportButton
          title="Doanh thu theo danh mục"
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
          <CategoryTable
            report={report}
            context={context}
            sort={sort}
            onSort={(key, direction) => {
              changeParams((params) => {
                writeSort(params, key, direction)
              })
            }}
          />
        )}
      </ScreenStateView>
      <RevenueNote />
    </div>
  )
}

interface CategoryTableProps {
  report: CategoryReport
  context: ReportContext
  sort: { key: CategorySortKey; direction: 'ASC' | 'DESC' }
  onSort: (key: CategorySortKey, direction: 'ASC' | 'DESC') => void
}

function CategoryTable({ report, context, sort, onSort }: CategoryTableProps) {
  const [openIds, setOpenIds] = useState<ReadonlySet<number>>(new Set())
  const headerProps = { current: sort, onSort }
  const parentIds = report.rows
    .filter((row) => row.children.length > 0)
    .map((row) => row.categoryId)
  const isAllOpen = parentIds.every((id) => openIds.has(id))

  function toggle(categoryId: number) {
    setOpenIds((current) => {
      const next = new Set(current)
      if (!next.delete(categoryId)) {
        next.add(categoryId)
      }
      return next
    })
  }

  const toggleAllLabel = isAllOpen ? 'Thu gọn tất cả' : 'Mở tất cả'

  return (
    <div className="report-table-scroll">
      <table className="report-table report-tree">
        <thead>
          <tr>
            <SortHeader
              sortKey="name"
              label="Danh mục"
              isNumber={false}
              {...headerProps}
              // Cùng cột với mũi tên từng dòng: mũi tên đôi mở, thu gọn mọi danh mục có con
              leading={
                <span className="report-expand-slot">
                  {parentIds.length > 0 && (
                    <button
                      type="button"
                      className="report-expand"
                      aria-expanded={isAllOpen}
                      aria-label={toggleAllLabel}
                      title={toggleAllLabel}
                      onClick={() => {
                        setOpenIds(isAllOpen ? new Set() : new Set(parentIds))
                      }}
                    >
                      <StrokeIcon>
                        <path d="M6 6l6 6-6 6M12 6l6 6-6 6" />
                      </StrokeIcon>
                    </button>
                  )}
                </span>
              }
            />
            <SortHeader sortKey="quantity" label="SL bán" {...headerProps} />
            <SortHeader sortKey="netRevenue" label="DT thuần" {...headerProps} />
            {context.showsProfit && (
              <>
                <SortHeader sortKey="costAmount" label="Giá vốn" {...headerProps} />
                <SortHeader sortKey="grossProfit" label="Lợi nhuận gộp" {...headerProps} />
              </>
            )}
          </tr>
          {/* Dòng tổng ngay dưới tiêu đề cột; chỉ cộng danh mục cha (NT15) */}
          <tr className="report-total">
            <th scope="row">
              <span className="report-tree-name">Tổng: {report.categoryCount}</span>
            </th>
            {/* Thanh 100% giữ số tiền dòng tổng thẳng cột với các dòng dưới */}
            <CategoryFigureCells
              figures={report}
              totalRevenue={report.netRevenue}
              showsProfit={context.showsProfit}
            />
          </tr>
        </thead>
        <tbody>
          {sortedBy(report.rows, sort, (row) => row.name).map((row) => (
            <CategoryRows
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
        </tbody>
      </table>
    </div>
  )
}

interface CategoryRowsProps {
  row: CategoryReportRow
  totalRevenue: number
  context: ReportContext
  sort: CategoryTableProps['sort']
  isOpen: boolean
  onToggle: () => void
}

/** Danh mục cha; có con thì mũi tên bên trái mở các con thụt vào, và dòng "Trực tiếp" nếu có bán ở cha (M15). */
function CategoryRows({ row, totalRevenue, context, sort, isOpen, onToggle }: CategoryRowsProps) {
  const hasChildren = row.children.length > 0
  return (
    <>
      <tr className="report-parent">
        <th scope="row">
          <span className="report-tree-cell">
            {/* Ô mũi tên luôn chiếm chỗ để tên danh mục có con và không có con thẳng hàng */}
            <span className="report-expand-slot">
              {hasChildren && (
                <button
                  type="button"
                  className="report-expand"
                  aria-expanded={isOpen}
                  aria-label={`${isOpen ? 'Thu gọn' : 'Mở'} danh mục con của ${row.name}`}
                  onClick={onToggle}
                >
                  <StrokeIcon>
                    <path d="M9 6l6 6-6 6" />
                  </StrokeIcon>
                </button>
              )}
            </span>
            <Link to={productReportPath({ ...context, ...wholeCategory(row.categoryId) })}>
              {row.name}
            </Link>
          </span>
        </th>
        <CategoryFigureCells
          figures={row}
          totalRevenue={totalRevenue}
          showsProfit={context.showsProfit}
        />
      </tr>
      {isOpen &&
        sortedBy(row.children, sort, (child) => child.name).map((child) => (
          <tr key={child.isDirect ? 'direct' : child.categoryId} className="report-child">
            <th scope="row">
              <span className="report-tree-cell report-tree-child">
                {/* Bán trực tiếp ở cha không có màn riêng: M16 của cha đã gồm phần này */}
                {child.isDirect ? (
                  <span>Trực tiếp</span>
                ) : (
                  <Link
                    to={productReportPath({
                      ...context,
                      categoryId: child.categoryId,
                      parentCategoryId: row.categoryId,
                    })}
                  >
                    {child.name}
                  </Link>
                )}
              </span>
            </th>
            <CategoryFigureCells
              figures={child}
              totalRevenue={totalRevenue}
              showsProfit={context.showsProfit}
            />
          </tr>
        ))}
    </>
  )
}

interface CategoryFigureCellsProps {
  figures: SoldFigures
  totalRevenue: number
  showsProfit: boolean
}

/** Như FigureCells, thêm thanh tỉ lệ trên tổng doanh thu dưới số tiền để so các danh mục bằng mắt. */
function CategoryFigureCells({ figures, totalRevenue, showsProfit }: CategoryFigureCellsProps) {
  const share = revenueSharePercent(figures.netRevenue, totalRevenue)
  return (
    <>
      <td className="report-number">{formatDecimal(figures.quantity)}</td>
      <td className="report-number">
        <span className="report-amount-with-share">
          {formatMoney(figures.netRevenue)}
          {share !== null && (
            <span className="report-share" title={`${String(share)}% doanh thu`}>
              <ShareBar percent={share} />
              <span className="visually-hidden">{share}% doanh thu</span>
            </span>
          )}
        </span>
      </td>
      {showsProfit && <ProfitCells figures={figures} />}
    </>
  )
}

/** Vẽ bằng SVG vì CSP chặn thuộc tính style nội tuyến; số % đọc cho trình đọc màn hình nên thanh chỉ để nhìn. */
function ShareBar({ percent }: { percent: number }) {
  return (
    <svg className="report-share-bar" aria-hidden="true" focusable="false">
      <rect className="report-share-track" width="100%" height="100%" rx="3" />
      <rect className="report-share-fill" width={`${String(percent)}%`} height="100%" rx="3" />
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
