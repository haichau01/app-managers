import { useState } from 'react'
import { Link } from 'react-router'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import type { CategoryReport, CategoryReportRow } from './reportsApi'
import { productReportPath, wholeCategory, type ReportContext } from './reportsPaths'
import { FigureCells, ReportToolbar, RevenueNote, SortHeader } from './ReportParts'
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

/** M15: doanh thu từng thư mục (F30), chỉ chủ tiệm. Chỉ hiện thư mục có bán trong kỳ; bấm thư mục ra M16. */
export function CategoryReportPage() {
  const { context, today, searchParams, changeParams } = useReportContext()
  const sort = readSort(searchParams, sortKeys, defaultSort)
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
    <div className="report-table-scroll">
      <table className="report-table">
        <thead>
          <tr>
            <SortHeader sortKey="name" label="Thư mục" isNumber={false} {...headerProps} />
            <SortHeader sortKey="quantity" label="SL bán" {...headerProps} />
            <SortHeader sortKey="netRevenue" label="DT thuần" {...headerProps} />
            {context.showsProfit && (
              <>
                <SortHeader sortKey="costAmount" label="Giá vốn" {...headerProps} />
                <SortHeader sortKey="grossProfit" label="Lợi nhuận gộp" {...headerProps} />
              </>
            )}
          </tr>
          {/* Dòng tổng ngay dưới tiêu đề cột; chỉ cộng thư mục cha (NT15) */}
          <tr className="report-total">
            <th scope="row">Tổng: {report.categoryCount}</th>
            <FigureCells figures={report} showsProfit={context.showsProfit} />
          </tr>
        </thead>
        <tbody>
          {sortedBy(report.rows, sort, (row) => row.name).map((row) => (
            <CategoryRows
              key={row.categoryId}
              row={row}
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
  context: ReportContext
  sort: CategoryTableProps['sort']
  isOpen: boolean
  onToggle: () => void
}

/** Thư mục cha; có con thì nút mũi tên mở các con thụt vào, và dòng "Trực tiếp" nếu có bán ở cha (M15). */
function CategoryRows({ row, context, sort, isOpen, onToggle }: CategoryRowsProps) {
  const hasChildren = row.children.length > 0
  return (
    <>
      <tr>
        <th scope="row">
          <span className="report-name-cell">
            {/* Dòng không có con vẫn giữ chỗ nút mở để tên các thư mục thẳng hàng */}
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
            <Link to={productReportPath({ ...context, ...wholeCategory(row.categoryId) })}>
              {row.name}&nbsp;›
            </Link>
          </span>
        </th>
        <FigureCells figures={row} showsProfit={context.showsProfit} />
      </tr>
      {isOpen &&
        sortedBy(row.children, sort, (child) => child.name).map((child) => (
          <tr key={child.isDirect ? 'direct' : child.categoryId} className="report-child">
            <th scope="row">
              {/* Bán trực tiếp ở cha không có màn riêng: M16 của cha đã gồm phần này */}
              {child.isDirect ? (
                <span className="report-indent">Trực tiếp</span>
              ) : (
                <Link
                  className="report-indent"
                  to={productReportPath({
                    ...context,
                    categoryId: child.categoryId,
                    parentCategoryId: row.categoryId,
                  })}
                >
                  {child.name}&nbsp;›
                </Link>
              )}
            </th>
            <FigureCells figures={child} showsProfit={context.showsProfit} />
          </tr>
        ))}
    </>
  )
}
