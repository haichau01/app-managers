import { useState } from 'react'
import { Link } from 'react-router'
import { backToMore } from '../../../shared/morePage'
import { PageHeader } from '../../../shared/PageHeader'
import { Pagination } from '../../../shared/Pagination'
import { defaultPageSize } from '../../../shared/usePagedList'
import { SearchIcon } from '../../../shared/SearchIcon'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import { toCategoryRows } from '../catalog/categories/categoryTree'
import { useCategories } from '../catalog/categories/useCategories'
import { maxSearchLength } from '../common/listSearch'
import type { ProductReport } from './reportsApi'
import {
  categoryQuery,
  productInvoicesPath,
  reportParams,
  type ReportContext,
} from './reportsPaths'
import { FigureCells, ReportToolbar, RevenueNote, SortHeader } from './ReportParts'
import { useProductReport } from './useReports'
import { useReportContext } from './useReportContext'
import { readSort, sortedBy, writeSort, type FigureSortKey } from './reportSort'
import { ExportButton } from '../exports/ExportButton'
import { reportExportParams, reportFilterLines } from './reportExports'
import './reports.css'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

// Cùng số dòng mỗi trang như danh sách theo trang của máy chủ (8.4)
const productsPerPage = defaultPageSize

type ProductSortKey = FigureSortKey | 'name'

const sortKeys: readonly ProductSortKey[] = [
  'name',
  'quantity',
  'netRevenue',
  'costAmount',
  'grossProfit',
]
const defaultSort = { key: 'netRevenue', direction: 'DESC' } as const

/** M16: doanh thu từng hàng hoá (F31), chỉ chủ tiệm. Mở trực tiếp thì danh mục là "Tất cả"; bấm hàng ra M17. */
export function ProductReportPage() {
  const { context, today, searchParams, changeParams } = useReportContext()
  const sort = readSort(searchParams, sortKeys, defaultSort)
  const [search, setSearch] = useState(searchParams.get(reportParams.search) ?? '')
  const debouncedSearch = useDebouncedValue(search, searchDelayMs)
  const query = useProductReport(context.period, context, debouncedSearch)
  const categoryName = query.data?.categoryName

  return (
    <div className="report-page list-page">
      {/* Tab và đường dẫn đã nói đang xem gì: tiêu đề chỉ cho trình đọc màn hình (C13) */}
      <PageHeader title="Báo cáo theo hàng hoá" back={backToMore} />
      <ReportToolbar view="PRODUCTS" context={context} today={today} changeParams={changeParams}>
        <ExportButton
          title="Doanh thu theo hàng hoá"
          target={{
            report: 'report-products',
            params: productExportParams(context, debouncedSearch),
          }}
          filterLines={reportFilterLines(
            context,
            productFilterLines(categoryName, debouncedSearch),
          )}
        />
      </ReportToolbar>
      <div className="report-filters">
        <CategorySelect
          selectedId={context.categoryId}
          onSelect={(categoryId) => {
            changeParams((params) => {
              params.delete(reportParams.parentCategoryId)
              if (categoryId === null) {
                params.delete(reportParams.categoryId)
                return
              }
              params.set(reportParams.categoryId, String(categoryId))
            })
          }}
        />
        <div className="search-field">
          <SearchIcon />
          <label className="visually-hidden" htmlFor="report-search">
            Tìm hàng
          </label>
          <input
            id="report-search"
            className="text-input"
            type="search"
            maxLength={maxSearchLength}
            value={search}
            placeholder="Tên hoặc mã, gõ không dấu cũng được"
            autoComplete="off"
            onChange={(event) => {
              setSearch(event.target.value)
              // Giữ từ khoá trên địa chỉ trang để quay lại từ M17 vẫn còn (mục 3.3)
              const text = event.target.value
              changeParams((params) => {
                if (text === '') {
                  params.delete(reportParams.search)
                  return
                }
                params.set(reportParams.search, text)
              })
            }}
          />
        </div>
      </div>
      <ScreenStateView
        state={queryScreenState(query, (report) => report.rows.length === 0)}
        emptyMessage={
          debouncedSearch.trim() === ''
            ? 'Không có doanh thu trong thời gian này'
            : `Không tìm thấy "${debouncedSearch.trim()}"`
        }
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(report) => (
          <ProductTable
            // Đổi bộ lọc, kỳ hay cách xếp thì về trang 1
            key={JSON.stringify([context.period, context.categoryId, debouncedSearch, sort])}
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

/** Danh mục: Tất cả, rồi cây 2 cấp; con thụt vào. Danh mục cha gồm cả các con. */
function CategorySelect({
  selectedId,
  onSelect,
}: {
  selectedId: number | null
  onSelect: (categoryId: number | null) => void
}) {
  const categoriesQuery = useCategories()
  const rows = toCategoryRows(categoriesQuery.data ?? [])
  return (
    <div className="report-category">
      <label className="visually-hidden" htmlFor="report-category">
        Danh mục
      </label>
      <select
        id="report-category"
        className="text-input"
        value={selectedId ?? ''}
        onChange={(event) => {
          onSelect(event.target.value === '' ? null : Number(event.target.value))
        }}
      >
        <option value="">Tất cả danh mục</option>
        {rows.map((row) => (
          <option key={row.category.id} value={row.category.id}>
            {row.parent === null ? row.category.name : `${row.parent.name} > ${row.category.name}`}
          </option>
        ))}
      </select>
    </div>
  )
}

interface ProductTableProps {
  report: ProductReport
  context: ReportContext
  sort: { key: ProductSortKey; direction: 'ASC' | 'DESC' }
  onSort: (key: ProductSortKey, direction: 'ASC' | 'DESC') => void
}

function ProductTable({ report, context, sort, onSort }: ProductTableProps) {
  const [page, setPage] = useState(1)
  const headerProps = { current: sort, onSort }
  // Máy chủ trả mọi hàng có bán trong kỳ; chia trang ở máy để bảng không quá dài
  const firstIndex = (page - 1) * productsPerPage
  const shownRows = sortedBy(report.rows, sort, (row) => row.productName).slice(
    firstIndex,
    firstIndex + productsPerPage,
  )
  return (
    <>
      <div className="report-table-scroll">
        <table className="report-table">
          <thead>
            <tr>
              <SortHeader sortKey="name" label="Hàng hoá" isNumber={false} {...headerProps} />
              <SortHeader sortKey="quantity" label="SL bán" {...headerProps} />
              <SortHeader sortKey="netRevenue" label="DT thuần" {...headerProps} />
              {context.showsProfit && (
                <>
                  <SortHeader sortKey="costAmount" label="Giá vốn" {...headerProps} />
                  <SortHeader sortKey="grossProfit" label="Lợi nhuận gộp" {...headerProps} />
                </>
              )}
            </tr>
            <tr className="report-total">
              <th scope="row">
                {report.isFiltered ? 'Tổng theo bộ lọc' : 'Tổng'}: {report.productCount}
              </th>
              <FigureCells figures={report} showsProfit={context.showsProfit} />
            </tr>
          </thead>
          <tbody>
            {shownRows.map((row) => (
              <tr key={row.productId}>
                <th scope="row">
                  {/* Điện thoại: mã hàng nằm dưới tên hàng (M16) */}
                  <Link className="report-product" to={productInvoicesPath(context, row.productId)}>
                    <span>{row.productName}</span>
                    <span className="note">{row.productCode}</span>
                  </Link>
                </th>
                <FigureCells figures={row} showsProfit={context.showsProfit} />
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <Pagination
        page={page}
        pageSize={productsPerPage}
        totalItems={report.rows.length}
        itemName="hàng hoá"
        onChange={setPage}
      />
    </>
  )
}

function productExportParams(context: ReportContext, search: string): Record<string, string> {
  const params = { ...reportExportParams(context), ...categoryQuery(context) }
  if (search.trim() !== '') {
    params.search = search.trim()
  }
  return params
}

function productFilterLines(categoryName: string | null | undefined, search: string): string[] {
  const lines: string[] = []
  if (categoryName) {
    lines.push(`Danh mục: ${categoryName}`)
  }
  if (search.trim() !== '') {
    lines.push(`Tìm: ${search.trim()}`)
  }
  return lines
}
