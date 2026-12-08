import { useState } from 'react'
import { Link } from 'react-router'
import { formatDecimal, formatMoney } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { SearchIcon } from '../../../shared/SearchIcon'
import { PagedListFooter } from '../../../shared/PagedListFooter'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useDebouncedValue } from '../../../shared/useDebouncedValue'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import { CategoryTabs } from '../catalog/categories/CategoryTabs'
import { useCategories } from '../catalog/categories/useCategories'
import { formatStockQuantity, isOutOfStock } from '../common/stockQuantity'
import type { StockFilter, StockItem, StockListFilter } from './inventoryApi'
import { newStockDocumentPath, stockMovementsPath } from './inventoryPaths'
import { useStockList } from './useInventory'
import { ExportButton } from '../exports/ExportButton'
import './inventory.css'
import { maxSearchLength } from '../common/listSearch'

// Gõ xong mới tìm, không gọi máy chủ sau mỗi chữ
const searchDelayMs = 400

const productsPath = '/products'

/** M23: tìm → danh mục → lọc hết hoặc âm (nút bật tắt) → tổng giá trị tồn → danh sách (F44). Chỉ chủ tiệm. */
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
        {/* Một nút bật tắt thay cho cặp Tất cả / Hết hoặc âm: tránh hai nút Tất cả cạnh nhau với hàng danh mục */}
        <div className="filter-buttons filter-row-side">
          <button
            type="button"
            className="filter-button"
            aria-pressed={filter === 'OUT_OF_STOCK'}
            onClick={() => {
              setFilter(filter === 'OUT_OF_STOCK' ? 'ALL' : 'OUT_OF_STOCK')
            }}
          >
            Chỉ hàng hết hoặc âm
          </button>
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
  const list = useStockList(filter)
  const totalStockValue = list.firstPage?.totalStockValue
  const isUnfiltered =
    filter.search.trim() === '' && filter.categoryId === null && filter.filter === 'ALL'

  return (
    <>
      {/* Xuất cạnh tổng, không chiếm một hàng riêng */}
      <div className="summary-row">
        {totalStockValue !== undefined && (
          <dl className="inventory-total">
            <div>
              <dt>Tổng giá trị tồn</dt>
              <dd className="amount">{formatMoney(totalStockValue)}</dd>
            </div>
          </dl>
        )}
        <ExportButton
          title="Tồn kho"
          target={{ report: 'stock', params: {} }}
          filterLines={['Mọi hàng theo dõi kho, tại lúc xuất']}
        />
      </div>
      <ScreenStateView
        state={list.state}
        emptyMessage={emptyMessageOf(filter)}
        onRetry={list.retry}
      >
        {(items) => (
          <>
            {/* Tiêu đề cột chỉ có trên máy tính, để mắt dò; trình đọc màn hình đọc đủ chữ trong từng dòng (B3) */}
            <div className="list-columns-header inventory-columns" aria-hidden="true">
              <span>Hàng hoá</span>
              <span>Mã</span>
              <span>Tồn</span>
              <span>Giá vốn</span>
              <span>Giá trị tồn</span>
            </div>
            <ul ref={list.listRef} className="inventory-rows">
              {items.map((item) => (
                <li key={item.productId}>
                  <StockRow item={item} />
                </li>
              ))}
            </ul>
          </>
        )}
      </ScreenStateView>
      {/* Chưa có hàng nào theo dõi: bật ở M11 (M23, trạng thái riêng) */}
      {isUnfiltered && list.firstPage?.totalCount === 0 && (
        <Link className="button full-width" to={productsPath}>
          Mở danh sách hàng hoá
        </Link>
      )}
      <PagedListFooter list={list} itemName="hàng" />
    </>
  )
}

/** Tên, mã, tồn, giá vốn, giá trị tồn; tên trước mã như M11 (A10); bấm mở lịch sử nhập xuất (M23). */
function StockRow({ item }: { item: StockItem }) {
  const isNegative = item.stockQuantity.startsWith('-')
  return (
    <Link className="inventory-row" to={stockMovementsPath(item.productId)}>
      <span className="inventory-row-name">{item.name}</span>
      <span className="note inventory-row-code">{item.code}</span>
      <span
        className={
          isOutOfStock(item.stockQuantity)
            ? 'inventory-row-stock inventory-out-of-stock'
            : 'inventory-row-stock'
        }
      >
        <span className="visually-hidden-on-desktop">Tồn </span>
        {formatStockQuantity(item.stockQuantity, item.unit)}
        {/* Điện thoại xuống dòng riêng; máy tính cùng ô để mọi hàng cao bằng nhau (8.4) */}
        {isNegative && <span className="inventory-row-warning">Hãy nhập hàng hoặc kiểm kho</span>}
      </span>
      {/* Điện thoại: một dòng nối bằng dấu ·; máy tính: hai cột số căn phải */}
      <span className="note inventory-row-cost">
        <span className="inventory-row-cost-price">
          <span className="visually-hidden-on-desktop">Giá vốn </span>
          {formatDecimal(item.costPrice)}đ
        </span>
        <span className="list-separator"> · </span>
        <span className="inventory-row-value">
          <span className="visually-hidden-on-desktop">Giá trị tồn </span>
          <span className={isNegative ? 'danger-amount' : undefined}>
            {formatMoney(item.stockValue)}
          </span>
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
    return 'Danh mục này chưa có hàng nào theo dõi tồn kho'
  }
  return 'Chưa có hàng nào theo dõi tồn kho'
}
