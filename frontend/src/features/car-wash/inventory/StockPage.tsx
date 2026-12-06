import { useState } from 'react'
import { Link } from 'react-router'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { SearchIcon } from '../../../shared/SearchIcon'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { CategoryTabs } from '../catalog/categories/CategoryTabs'
import { useCategories } from '../catalog/categories/useCategories'
import { formatStockQuantity, isOutOfStock } from '../common/stockQuantity'
import type { StockFilter, StockItem, StockListFilter } from './inventoryApi'
import { newStockDocumentPath, stockMovementsPath } from './inventoryPaths'
import { useStockList } from './useInventory'
import './inventory.css'
import { maxSearchLength } from '../common/listSearch'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

const productsPath = '/products'

const filters: readonly { filter: StockFilter; label: string }[] = [
  { filter: 'ALL', label: 'Tất cả' },
  { filter: 'OUT_OF_STOCK', label: 'Hết hoặc âm' },
]

/** M23: tìm → thư mục → lọc Tất cả / Hết hoặc âm → tổng giá trị tồn → danh sách (F44). Chỉ chủ tiệm. */
export function StockPage() {
  const [search, setSearch] = useState('')
  const [categoryId, setCategoryId] = useState<number | null>(null)
  const [filter, setFilter] = useState<StockFilter>('ALL')
  const categoriesQuery = useCategories()
  const [notice] = useNoticeFromPreviousPage()
  const listFilter: StockListFilter = {
    search: useDebouncedValue(search, searchDelayMs),
    categoryId,
    filter,
  }

  return (
    <div className="inventory-page list-page">
      {/* Máy tính: menu trên đã tô đậm trang đang mở, bỏ chữ tiêu đề cho gọn */}
      <PageHeading title="Tồn kho" className="visually-hidden-on-desktop" />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <div className="search-field">
        <SearchIcon />
        <label className="visually-hidden" htmlFor="stock-search">
          Tìm hàng
        </label>
        <input
          id="stock-search"
          className="text-input"
          type="search"
          maxLength={maxSearchLength}
          value={search}
          placeholder="Tên hoặc mã, gõ không dấu cũng được"
          autoComplete="off"
          onChange={(event) => {
            setSearch(event.target.value)
          }}
        />
      </div>
      <div className="filter-row">
        <div className="filter-row-main">
          {categoriesQuery.data && (
            <CategoryTabs
              categories={categoriesQuery.data}
              selectedId={categoryId}
              onSelect={setCategoryId}
            />
          )}
        </div>
        <div className="filter-buttons filter-row-side" role="group" aria-label="Lọc tồn">
          {filters.map((candidate) => (
            <button
              key={candidate.filter}
              type="button"
              className="filter-button"
              aria-pressed={candidate.filter === filter}
              onClick={() => {
                setFilter(candidate.filter)
              }}
            >
              {candidate.label}
            </button>
          ))}
        </div>
      </div>
      <StockList filter={listFilter} />
      {/* Nhập hàng là nút chính; Kiểm kho nút phụ (8.3: mỗi màn một nút chính) */}
      <div className="inventory-actions sticky-action list-page-action">
        <Link className="button" to={newStockDocumentPath('STOCKTAKE')}>
          Kiểm kho
        </Link>
        <Link className="button-primary" to={newStockDocumentPath('PURCHASE')}>
          Nhập hàng
        </Link>
      </div>
    </div>
  )
}

function StockList({ filter }: { filter: StockListFilter }) {
  const listQuery = useStockList(filter)
  const totalStockValue = listQuery.data?.pages[0]?.totalStockValue
  const isUnfiltered =
    filter.search.trim() === '' && filter.categoryId === null && filter.filter === 'ALL'

  return (
    <>
      {totalStockValue !== undefined && (
        <dl className="inventory-total">
          <div>
            <dt>Tổng giá trị tồn</dt>
            <dd className="amount">{formatMoney(totalStockValue)}</dd>
          </div>
        </dl>
      )}
      <ScreenStateView
        state={queryScreenState(listQuery, (data) =>
          data.pages.every((page) => page.items.length === 0),
        )}
        emptyMessage={emptyMessageOf(filter)}
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(data) => (
          <ul className="inventory-rows">
            {data.pages
              .flatMap((page) => page.items)
              .map((item) => (
                <li key={item.productId}>
                  <StockRow item={item} />
                </li>
              ))}
          </ul>
        )}
      </ScreenStateView>
      {/* Chưa có hàng nào theo dõi: bật ở M11 (M23, trạng thái riêng) */}
      {isUnfiltered && listQuery.data?.pages[0]?.totalCount === 0 && (
        <Link className="button full-width" to={productsPath}>
          Mở danh sách sản phẩm
        </Link>
      )}
      {listQuery.hasNextPage && (
        <button
          type="button"
          className="button full-width"
          disabled={listQuery.isFetchingNextPage}
          onClick={() => {
            void listQuery.fetchNextPage()
          }}
        >
          {listQuery.isFetchingNextPage ? 'Đang tải...' : 'Xem thêm'}
        </button>
      )}
    </>
  )
}

/** Mã, tên, tồn, giá vốn, giá trị tồn; bấm mở lịch sử nhập xuất (M23). */
function StockRow({ item }: { item: StockItem }) {
  const isNegative = item.stockQuantity.startsWith('-')
  return (
    <Link className="inventory-row" to={stockMovementsPath(item.productId)}>
      <span className="inventory-row-name">
        {item.code} {item.name}
      </span>
      <span className={isOutOfStock(item.stockQuantity) ? 'inventory-out-of-stock' : undefined}>
        Tồn {formatStockQuantity(item.stockQuantity, item.unit)}
      </span>
      {isNegative && <span className="inventory-out-of-stock">Hãy nhập hàng hoặc kiểm kho</span>}
      <span className="note">
        Giá vốn {formatDecimal(item.costPrice)}đ · Giá trị tồn{' '}
        <span className={isNegative ? 'danger-amount' : undefined}>
          {formatMoney(item.stockValue)}
        </span>
      </span>
    </Link>
  )
}

function emptyMessageOf(filter: StockListFilter): string {
  const search = filter.search.trim()
  if (search !== '') {
    return `Không tìm thấy "${search}"`
  }
  if (filter.filter === 'OUT_OF_STOCK') {
    return 'Không có hàng nào hết hoặc âm'
  }
  if (filter.categoryId !== null) {
    return 'Thư mục này chưa có hàng nào theo dõi tồn kho'
  }
  return 'Chưa có hàng nào theo dõi tồn kho'
}
