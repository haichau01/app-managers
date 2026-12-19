import { useState } from 'react'
import { Link } from 'react-router'
import { StrokeIcon } from '../../../shared/icons/StrokeIcon'
import { backToMore } from '../../../shared/morePage'
import { PageHeader } from '../../../shared/PageHeader'
import { periodLabel } from '../../../shared/period/period'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import type { CategoryReportRow } from './reportsApi'
import type { ReportContext } from './reportsPaths'
import { CategoryList } from './CategoryList'
import type {
  CategoryRowsViewProps,
  CategorySortKey,
  CategoryTableProps,
  OpenRows,
} from './categoryReportView'
import { categoryLink, childCategoryLink } from './categoryLinks'
import {
  ChevronCell,
  FigureCells,
  ReportToolbar,
  ReportTotalCard,
  RevenueNote,
  SortHeader,
} from './ReportParts'
import { ShareCell } from './RevenueShare'
import { useCategoryReport } from './useReports'
import { useReportContext } from './useReportContext'
import { readSort, sortedBy, writeSort } from './reportSort'
import { ExportButton } from '../exports/ExportButton'
import { reportExportParams, reportFilterLines } from './reportExports'
import './reports.css'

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
    <div className="report-page">
      <PageHeader
        title="Báo cáo"
        back={backToMore}
        note={<span className="wide-only">Theo danh mục</span>}
        actions={
          <ExportButton
            title="Doanh thu theo danh mục"
            target={{ report: 'report-categories', params: reportExportParams(context) }}
            filterLines={reportFilterLines(context, [])}
          />
        }
      />
      <ReportToolbar
        view="CATEGORIES"
        context={context}
        today={today}
        changeParams={changeParams}
      />
      <div className="report-main">
        <ScreenStateView
          state={queryScreenState(query, (report) => report.rows.length === 0)}
          emptyMessage="Không có doanh thu trong thời gian này"
          onRetry={() => {
            void query.refetch()
          }}
        >
          {(report) => (
            <CategoryReportView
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
    </div>
  )
}

/** Thẻ tổng rồi bảng (máy tính) hoặc danh sách dòng (điện thoại); hai cách cùng trạng thái mở danh mục con. */
function CategoryReportView({ report, context, sort, onSort }: CategoryTableProps) {
  const isDesktop = useIsDesktop()
  const [openIds, setOpenIds] = useState<ReadonlySet<number>>(new Set())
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

  const rows: OpenRows = {
    openIds,
    onToggle: toggle,
    toggleAll:
      parentIds.length === 0
        ? null
        : {
            label: isAllOpen ? 'Thu gọn tất cả' : 'Mở tất cả',
            isAllOpen,
            run: () => {
              setOpenIds(isAllOpen ? new Set() : new Set(parentIds))
            },
          },
  }
  const shared = { report, context, sort, onSort, rows }

  return (
    <>
      <ReportTotalCard
        title={`Doanh thu thuần · ${periodLabel(context.period)}`}
        countLabel="Danh mục có bán"
        count={report.categoryCount}
        figures={report}
        showsProfit={context.showsProfit}
      />
      {isDesktop ? <CategoryTable {...shared} /> : <CategoryList {...shared} />}
    </>
  )
}

function CategoryTable({ report, context, sort, onSort, rows }: CategoryRowsViewProps) {
  const headerProps = { current: sort, onSort }
  const { toggleAll } = rows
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
                  {toggleAll && (
                    <button
                      type="button"
                      className="report-expand"
                      aria-expanded={toggleAll.isAllOpen}
                      aria-label={toggleAll.label}
                      title={toggleAll.label}
                      onClick={toggleAll.run}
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
            <th scope="col" className="report-share-column">
              Tỷ trọng
            </th>
            <td />
          </tr>
        </thead>
        <tbody>
          {sortedBy(report.rows, sort, (row) => row.name).map((row) => (
            <CategoryRows
              key={row.categoryId}
              row={row}
              context={context}
              sort={sort}
              totalRevenue={report.netRevenue}
              isOpen={rows.openIds.has(row.categoryId)}
              onToggle={() => {
                rows.onToggle(row.categoryId)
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
  totalRevenue: number
  isOpen: boolean
  onToggle: () => void
}

/** Danh mục cha; có con thì mũi tên bên trái mở các con thụt vào, và dòng "Trực tiếp" nếu có bán ở cha (M15). */
function CategoryRows({ row, context, sort, totalRevenue, isOpen, onToggle }: CategoryRowsProps) {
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
            <Link to={categoryLink(context, row)}>{row.name}</Link>
          </span>
        </th>
        <FigureCells figures={row} showsProfit={context.showsProfit} />
        <ShareCell revenue={row.netRevenue} total={totalRevenue} />
        <ChevronCell />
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
                  <Link to={childCategoryLink(context, child, row)}>{child.name}</Link>
                )}
              </span>
            </th>
            <FigureCells figures={child} showsProfit={context.showsProfit} />
            <ShareCell revenue={child.netRevenue} total={totalRevenue} />
            {child.isDirect ? <td /> : <ChevronCell />}
          </tr>
        ))}
    </>
  )
}
