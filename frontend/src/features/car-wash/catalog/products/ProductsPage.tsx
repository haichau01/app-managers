import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { PageHeading } from '../../../../shared/PageHeading'
import { Pagination } from '../../../../shared/Pagination'
import { formatMoney } from '../../../../shared/format/money'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import { useRowsThatFitScreen } from '../../../../shared/useRowsThatFitScreen'
import type { CategorySummary } from '../categories/categoriesApi'
import { CategoryTabs } from '../categories/CategoryTabs'
import { categoryIdParam, categorySearchParam, filterProducts } from './productFilters'
import type { ProductStatus, ProductSummary } from './productsApi'
import { productStatuses, productStatusLabel } from './productLabels'
import { useCatalog, type Catalog } from './useProducts'
import './products.css'

const statusSearchParam = 'status'
const pageSearchParam = 'page'
// Điện thoại: 50 dòng mỗi trang như M15, M21. Máy tính: vừa một màn, không cuộn
const productsPerPageOnMobile = 50

/** M11: tìm kiếm → tab danh mục → lọc Đang bán/Ngừng bán → danh sách → Thêm mới hàng hoá. */
export function ProductsPage() {
  const { state, retry } = useCatalog()
  const [notice] = useNoticeFromPreviousPage()

  return (
    <>
      {/* Máy tính: menu trên đã tô đậm "Hàng hoá", tab trình duyệt có tên trang, nhãn ô tìm nói "hàng hoá"; bỏ chữ tiêu đề cho gọn */}
      <PageHeading title="Hàng hoá" className="visually-hidden-on-desktop" />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView state={state} emptyMessage="" onRetry={retry}>
        {(catalog) => <ProductCatalog catalog={catalog} />}
      </ScreenStateView>
    </>
  )
}

function ProductCatalog({ catalog }: { catalog: Catalog }) {
  const [searchParams, setSearchParams] = useSearchParams()
  const [search, setSearch] = useState('')
  // Danh mục, trạng thái trên đường dẫn: M10 mở M11 lọc sẵn, quay lại từ trang hàng hoá vẫn giữ lọc
  const categoryId = categoryIdParam(searchParams, catalog.categories)
  const status: ProductStatus =
    searchParams.get(statusSearchParam) === 'DISCONTINUED' ? 'DISCONTINUED' : 'ON_SALE'
  const visible = filterProducts(catalog.products, catalog.categories, {
    search,
    categoryId,
    status,
  })
  const { rows: productsPerPage, listRef } = useRowsThatFitScreen(productsPerPageOnMobile)
  const totalPages = Math.max(1, Math.ceil(visible.length / productsPerPage))
  // Trang trên đường dẫn để quay lại từ trang hàng hoá vẫn đúng trang; số lạ thì về trang gần nhất
  const page = Math.min(Math.max(1, Number(searchParams.get(pageSearchParam)) || 1), totalPages)
  const pageProducts = visible.slice((page - 1) * productsPerPage, page * productsPerPage)

  function changePage(nextPage: number) {
    const next = new URLSearchParams(searchParams)
    next.set(pageSearchParam, String(nextPage))
    setSearchParams(next, { replace: true })
  }

  function changeFilter(name: string, value: string | null) {
    const next = new URLSearchParams(searchParams)
    // Đổi lọc thì danh sách khác, bắt đầu lại từ trang 1
    next.delete(pageSearchParam)
    if (value === null) {
      next.delete(name)
    } else {
      next.set(name, value)
    }
    setSearchParams(next, { replace: true })
  }

  return (
    <div className="product-catalog list-page">
      {/* Kính lúp thay nhãn chữ cho gọn; trình đọc màn hình đọc aria-label */}
      <div className="search-field">
        <SearchIcon />
        <input
          className="text-input"
          type="search"
          aria-label="Tìm hàng hoá"
          value={search}
          placeholder="Tên hoặc mã, gõ không dấu cũng được"
          autoComplete="off"
          onChange={(event) => {
            setSearch(event.target.value)
            changeFilter(pageSearchParam, null)
          }}
        />
      </div>
      <div className="filter-row">
        <div className="filter-row-main">
          <CategoryTabs
            categories={catalog.categories}
            selectedId={categoryId}
            onSelect={(selectedId) => {
              changeFilter(categorySearchParam, selectedId === null ? null : String(selectedId))
            }}
          />
        </div>
        <div className="filter-buttons filter-row-side" role="group" aria-label="Trạng thái">
          {productStatuses.map((filter) => (
            <button
              key={filter}
              type="button"
              className="filter-button"
              aria-pressed={status === filter}
              onClick={() => {
                changeFilter(statusSearchParam, filter === 'ON_SALE' ? null : filter)
              }}
            >
              {productStatusLabel(filter)}
            </button>
          ))}
        </div>
      </div>
      <ProductList
        listRef={listRef}
        products={pageProducts}
        categories={catalog.categories}
        emptyMessage={emptyMessageOf({
          isSearchedOrInCategory: search !== '' || categoryId !== null,
          status,
          hasAnyProduct: catalog.products.length > 0,
        })}
      />
      <Pagination
        page={page}
        pageSize={productsPerPage}
        totalItems={visible.length}
        itemName="hàng hoá"
        onChange={changePage}
      />
      {/* Nút chính cuối danh sách, cố định dưới màn trên điện thoại (8.3), cùng hàng ô tìm trên máy tính; tự điền danh mục đang mở (5.2) */}
      <Link
        className="button-primary full-width sticky-action products-add list-page-action"
        to={{
          pathname: 'new',
          search: categoryId === null ? '' : `${categorySearchParam}=${String(categoryId)}`,
        }}
      >
        Thêm mới hàng hoá
      </Link>
    </div>
  )
}

interface EmptyListContext {
  isSearchedOrInCategory: boolean
  status: ProductStatus
  hasAnyProduct: boolean
}

/** Câu khi danh sách trống phải nói đúng lý do (7.0, trạng thái Trống). */
function emptyMessageOf({
  isSearchedOrInCategory,
  status,
  hasAnyProduct,
}: EmptyListContext): string {
  if (isSearchedOrInCategory) {
    return 'Không có hàng hoá nào khớp. Thử bỏ bớt điều kiện lọc.'
  }
  if (!hasAnyProduct) {
    return 'Chưa có hàng hoá'
  }
  return status === 'DISCONTINUED' ? 'Không có hàng hoá ngừng bán' : 'Không có hàng hoá đang bán'
}

interface ProductListProps {
  listRef: (list: HTMLElement | null) => void
  products: readonly ProductSummary[]
  categories: readonly CategorySummary[]
  emptyMessage: string
}

/** Điện thoại: thẻ; máy tính: các cột thẳng hàng như bảng (M11). */
function ProductList({ listRef, products, categories, emptyMessage }: ProductListProps) {
  if (products.length === 0) {
    return <p className="screen-state">{emptyMessage}</p>
  }

  const nameById = new Map(categories.map((category) => [category.id, category.name]))

  return (
    <>
      {/* Tiêu đề cột chỉ có trên máy tính, để mắt dò; trình đọc màn hình đọc đủ chữ trong từng dòng (B3) */}
      <div className="list-columns-header product-columns" aria-hidden="true">
        <span>Hàng hoá</span>
        <span>Mã</span>
        <span>Danh mục</span>
        <span>Đơn vị</span>
        <span />
        <span>Giá bán</span>
      </div>
      <ul ref={listRef} className="product-list" aria-label="Danh sách hàng hoá">
        {products.map((product) => (
          <li key={product.id}>
            <Link className="product-item" to={String(product.id)}>
              <span className="product-name">{product.name}</span>
              {/* Điện thoại: một dòng nối bằng dấu ·; máy tính: mỗi phần một cột */}
              <span className="product-meta note">
                <span className="product-code">{product.code}</span>
                <span className="list-separator"> · </span>
                <span className="product-category">{nameById.get(product.categoryId) ?? ''}</span>
                {product.unit && (
                  <>
                    <span className="list-separator"> · </span>
                    <span className="product-unit">{product.unit}</span>
                  </>
                )}
              </span>
              <span className="product-price">
                <PriceText product={product} />
              </span>
              <span className="product-labels">
                {product.requiresPriceAtSale && (
                  <span className="product-label">Nhập giá khi bán</span>
                )}
                {product.status === 'DISCONTINUED' && (
                  <span className="product-label">Ngừng bán</span>
                )}
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </>
  )
}

/** Có giảm thì hiện giá sau giảm kèm giá gốc, như M03: "90.000đ (gốc 100.000đ)". */
function PriceText({ product }: { product: ProductSummary }) {
  if (product.discountedPrice === product.salePrice) {
    return <>{formatMoney(product.salePrice)}</>
  }
  return (
    <>
      {formatMoney(product.discountedPrice)}{' '}
      <span className="note">(gốc {formatMoney(product.salePrice)})</span>
    </>
  )
}
