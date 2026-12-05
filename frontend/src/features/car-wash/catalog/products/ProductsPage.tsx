import { useState } from 'react'
import { Link, useSearchParams } from 'react-router'
import { PageHeading } from '../../../../shared/PageHeading'
import { formatMoney } from '../../../../shared/format/money'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { useNoticeFromPreviousPage } from '../../../../shared/useNoticeFromPreviousPage'
import type { CategorySummary } from '../categories/categoriesApi'
import { toCategoryRows } from '../categories/categoryTree'
import { categoryIdParam, categorySearchParam, filterProducts } from './productFilters'
import type { ProductStatus, ProductSummary } from './productsApi'
import { productStatuses, productStatusLabel } from './productLabels'
import { useCatalog, type Catalog } from './useProducts'
import './products.css'

const statusSearchParam = 'status'

/** M11: tìm kiếm → tab thư mục → lọc Đang bán/Ngừng bán → danh sách → Thêm mới sản phẩm. */
export function ProductsPage() {
  const { state, retry } = useCatalog()
  const [notice] = useNoticeFromPreviousPage()

  return (
    <>
      <PageHeading title="Sản phẩm" />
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
  // Thư mục, trạng thái trên đường dẫn: M10 mở M11 lọc sẵn, quay lại từ trang sản phẩm vẫn giữ lọc
  const categoryId = categoryIdParam(searchParams, catalog.categories)
  const status: ProductStatus =
    searchParams.get(statusSearchParam) === 'DISCONTINUED' ? 'DISCONTINUED' : 'ON_SALE'
  const visible = filterProducts(catalog.products, catalog.categories, {
    search,
    categoryId,
    status,
  })

  function changeFilter(name: string, value: string | null) {
    const next = new URLSearchParams(searchParams)
    if (value === null) {
      next.delete(name)
    } else {
      next.set(name, value)
    }
    setSearchParams(next, { replace: true })
  }

  return (
    <div className="product-catalog">
      <div className="field">
        <label className="field-label" htmlFor="product-search">
          Tìm sản phẩm
        </label>
        <input
          id="product-search"
          className="text-input"
          type="search"
          value={search}
          placeholder="Tên hoặc mã, gõ không dấu cũng được"
          autoComplete="off"
          onChange={(event) => {
            setSearch(event.target.value)
          }}
        />
      </div>
      <CategoryTabs
        categories={catalog.categories}
        selectedId={categoryId}
        onSelect={(selectedId) => {
          changeFilter(categorySearchParam, selectedId === null ? null : String(selectedId))
        }}
      />
      <div className="filter-buttons" role="group" aria-label="Trạng thái">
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
      <ProductList
        products={visible}
        categories={catalog.categories}
        emptyMessage={emptyMessageOf({
          isSearchedOrInCategory: search !== '' || categoryId !== null,
          status,
          hasAnyProduct: catalog.products.length > 0,
        })}
      />
      {/* Nút chính cuối danh sách, cố định dưới màn trên điện thoại (8.3); tự điền thư mục đang mở (5.2) */}
      <Link
        className="button-primary full-width sticky-action products-add"
        to={{
          pathname: 'new',
          search: categoryId === null ? '' : `${categorySearchParam}=${String(categoryId)}`,
        }}
      >
        Thêm mới sản phẩm
      </Link>
    </div>
  )
}

interface CategoryTabsProps {
  categories: readonly CategorySummary[]
  selectedId: number | null
  onSelect: (categoryId: number | null) => void
}

/** Tab thư mục cấp 1; chọn thư mục có con thì hiện thêm hàng chọn thư mục con (F39). */
function CategoryTabs({ categories, selectedId, onSelect }: CategoryTabsProps) {
  const ordered = toCategoryRows(categories).map((row) => row.category)
  const parents = ordered.filter((category) => category.parentId === null)
  const selected = categories.find((category) => category.id === selectedId)
  const openParentId = selected?.parentId ?? selected?.id ?? null
  const children = ordered.filter(
    (category) => category.parentId !== null && category.parentId === openParentId,
  )

  return (
    <>
      <div className="filter-buttons filter-scroll" role="group" aria-label="Thư mục">
        <FilterButton
          label="Tất cả"
          isPressed={selectedId === null}
          onClick={() => {
            onSelect(null)
          }}
        />
        {parents.map((parent) => (
          <FilterButton
            key={parent.id}
            label={parent.name}
            isPressed={openParentId === parent.id}
            onClick={() => {
              onSelect(parent.id)
            }}
          />
        ))}
      </div>
      {children.length > 0 && openParentId !== null && (
        <div className="filter-buttons filter-scroll" role="group" aria-label="Thư mục con">
          <FilterButton
            label="Cả thư mục"
            isPressed={selectedId === openParentId}
            onClick={() => {
              onSelect(openParentId)
            }}
          />
          {children.map((child) => (
            <FilterButton
              key={child.id}
              label={child.name}
              isPressed={selectedId === child.id}
              onClick={() => {
                onSelect(child.id)
              }}
            />
          ))}
        </div>
      )}
    </>
  )
}

function FilterButton({
  label,
  isPressed,
  onClick,
}: {
  label: string
  isPressed: boolean
  onClick: () => void
}) {
  return (
    <button type="button" className="filter-button" aria-pressed={isPressed} onClick={onClick}>
      {label}
    </button>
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
    return 'Không có sản phẩm nào khớp. Thử bỏ bớt điều kiện lọc.'
  }
  if (!hasAnyProduct) {
    return 'Chưa có sản phẩm'
  }
  return status === 'DISCONTINUED' ? 'Không có sản phẩm ngừng bán' : 'Không có sản phẩm đang bán'
}

interface ProductListProps {
  products: readonly ProductSummary[]
  categories: readonly CategorySummary[]
  emptyMessage: string
}

/** Điện thoại: thẻ; máy tính: các cột thẳng hàng như bảng (M11). */
function ProductList({ products, categories, emptyMessage }: ProductListProps) {
  if (products.length === 0) {
    return <p className="screen-state">{emptyMessage}</p>
  }

  const nameById = new Map(categories.map((category) => [category.id, category.name]))

  return (
    <ul className="product-list" aria-label="Danh sách sản phẩm">
      {products.map((product) => (
        <li key={product.id}>
          <Link className="product-item" to={String(product.id)}>
            <span className="product-name">{product.name}</span>
            <span className="product-meta note">
              {product.code} · {nameById.get(product.categoryId) ?? ''}
              {product.unit && ` · ${product.unit}`}
            </span>
            <span className="product-price">
              <PriceText product={product} />
            </span>
            {product.requiresPriceAtSale && <span className="product-label">Nhập giá khi bán</span>}
            {product.status === 'DISCONTINUED' && <span className="product-label">Ngừng bán</span>}
          </Link>
        </li>
      ))}
    </ul>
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
