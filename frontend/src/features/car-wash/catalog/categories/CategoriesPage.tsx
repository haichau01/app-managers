import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { BreadcrumbHeading } from '../../../../shared/BreadcrumbHeading'
import { PageHeading } from '../../../../shared/PageHeading'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { Pagination } from '../../../../shared/Pagination'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { useRowsThatFitScreen } from '../../../../shared/useRowsThatFitScreen'
import { newOrderPath, returnToParam } from '../../sales/salesPaths'
import type { CategorySummary } from './categoriesApi'
import {
  searchCategoryRows,
  toCategoryRows,
  visibilityLabels,
  visibilityOf,
  type CategoryRow,
} from './categoryTree'
import { useCategories } from './useCategories'
import './categories.css'

const pageSearchParam = 'page'
const rowsPerPageOnMobile = 50

/** M10: danh mục cấp 1, các con thụt vào ngay dưới; ⋯ mở các việc với danh mục đó. */
export function CategoriesPage() {
  const query = useCategories()
  const [notice] = useNoticeFromPreviousPage()
  const [searchParams, setSearchParams] = useSearchParams()
  const [search, setSearch] = useState('')
  // M10: mở từ M03 thì có nút quay lại đơn đang nhập
  const opensFromOrder = searchParams.get(returnToParam) === newOrderPath

  return (
    <>
      {opensFromOrder ? (
        <BreadcrumbHeading to={newOrderPath} parentLabel="Đơn đang nhập" title="Danh mục" />
      ) : (
        // Máy tính: menu trên đã tô đậm "Danh mục"; bỏ chữ tiêu đề cho gọn như M11
        <PageHeading title="Danh mục" className="visually-hidden-on-desktop" />
      )}
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <div className="categories-page list-page">
        {/* Như ô tìm M11: kính lúp thay nhãn chữ; trình đọc màn hình đọc aria-label */}
        <div className="search-field">
          <SearchIcon />
          <input
            className="text-input"
            type="search"
            aria-label="Tìm danh mục"
            value={search}
            placeholder="Tên danh mục, gõ không dấu cũng được"
            autoComplete="off"
            onChange={(event) => {
              setSearch(event.target.value)
              // Kết quả tìm khác, bắt đầu lại từ trang 1
              const next = new URLSearchParams(searchParams)
              next.delete(pageSearchParam)
              setSearchParams(next, { replace: true })
            }}
          />
        </div>
        <ScreenStateView
          state={queryScreenState(query, (categories) => categories.length === 0)}
          emptyMessage="Chưa có danh mục"
          onRetry={() => {
            void query.refetch()
          }}
        >
          {(categories) => <CategoryList categories={categories} search={search} />}
        </ScreenStateView>
        {/* Nút chính cố định dưới màn trên điện thoại (8.3), góc phải trên cùng ở máy tính như M11 */}
        <Link
          className="button-primary full-width sticky-action categories-add list-page-action"
          to="new"
        >
          Thêm danh mục
        </Link>
      </div>
    </>
  )
}

/** Chia trang như M11: máy tính vừa một màn, điện thoại 50 dòng; trang giữ trên đường dẫn để quay lại đúng chỗ. */
function CategoryList({
  categories,
  search,
}: {
  categories: readonly CategorySummary[]
  search: string
}) {
  const [searchParams, setSearchParams] = useSearchParams()
  const rows = searchCategoryRows(toCategoryRows(categories), search)
  const { rows: rowsPerPage, listRef } = useRowsThatFitScreen(rowsPerPageOnMobile)
  const totalPages = Math.max(1, Math.ceil(rows.length / rowsPerPage))
  // Số lạ thì về trang gần nhất
  const page = Math.min(Math.max(1, Number(searchParams.get(pageSearchParam)) || 1), totalPages)
  const pageRows = rows.slice((page - 1) * rowsPerPage, page * rowsPerPage)

  function changePage(nextPage: number) {
    const next = new URLSearchParams(searchParams)
    next.set(pageSearchParam, String(nextPage))
    setSearchParams(next, { replace: true })
  }

  if (rows.length === 0) {
    return <p className="screen-state">Không có danh mục nào khớp.</p>
  }

  return (
    <>
      {/* Tiêu đề cột chỉ có trên máy tính, như M11 (B3) */}
      <div className="list-columns-header category-columns" aria-hidden="true">
        <span>Danh mục</span>
        <span>Hàng hoá đang bán</span>
        <span>Trạng thái</span>
      </div>
      <ul ref={listRef} className="category-list" aria-label="Danh sách danh mục">
        {pageRows.map((row, index) => (
          <CategoryListItem
            key={row.category.id}
            row={row}
            // Con đứng đầu trang mà cha ở trang trước: ghi tên cha để biết con thuộc đâu
            showsParentName={index === 0 && row.parent !== null}
          />
        ))}
      </ul>
      <Pagination
        page={page}
        pageSize={rowsPerPage}
        totalItems={rows.length}
        itemName="danh mục"
        onChange={changePage}
      />
    </>
  )
}

interface CategoryListItemProps {
  row: CategoryRow
  showsParentName: boolean
}

function CategoryListItem({ row, showsParentName }: CategoryListItemProps) {
  const { category } = row
  const visibility = visibilityOf(row)

  return (
    <li className={row.parent ? 'category-item category-child' : 'category-item'}>
      <div className="category-text">
        {/* M10: bấm dòng mở M11 lọc danh mục đó. M11 là mục cùng cấp với Danh mục trên menu */}
        <Link
          className="category-name"
          to={`../products?category=${String(category.id)}`}
          relative="path"
        >
          {showsParentName && row.parent && (
            <span className="category-parent-name">{row.parent.name} › </span>
          )}
          {category.name}
        </Link>
        {/* Máy tính: tiêu đề cột đã nói "Hàng hoá đang bán", chỉ hiện số */}
        <span className="note category-product-count">
          {category.onSaleProductCount}
          <span className="visually-hidden-on-desktop"> hàng hoá đang bán</span>
        </span>
        {visibility !== 'VISIBLE' && (
          <span className="category-hidden">{visibilityLabels[visibility]}</span>
        )}
      </div>
      <Link
        className="category-actions-link"
        to={String(category.id)}
        aria-label={`Việc với danh mục ${category.name}`}
      >
        <span aria-hidden="true">⋯</span>
      </Link>
    </li>
  )
}
