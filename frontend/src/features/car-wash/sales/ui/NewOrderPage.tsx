import { scrollHorizontallyWithWheel } from '../../../../shared/scrollHorizontallyWithWheel'
import { useState } from 'react'
import { Link, useNavigate } from 'react-router'
import { useSession } from '../../../auth/session'
import { canManageCarWash } from '../../../auth/userRole'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { CloseIcon } from '../../../../shared/CloseIcon'
import { ConfirmPanel } from '../../../../shared/ConfirmPanel'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { formatStockQuantity, isOutOfStock } from '../../common/stockQuantity'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeaderStatusSlot } from '../../../../shared/PageHeaderStatusSlot'
import { PageHeader } from '../../../../shared/PageHeader'
import { PageHeading } from '../../../../shared/PageHeading'
import { SearchIcon } from '../../../../shared/SearchIcon'
import { BottleIcon, DropIcon, PlusIcon, SettingsIcon, WrenchIcon } from './salesIcons'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import { priceDraft, type DraftOrder } from '../domain/draftOrder'
import {
  childCategories,
  parentCategories,
  visibleProducts,
  type CategorySelection,
} from '../domain/salesCatalogFilter'
import type { SalesCatalog, SalesProduct } from '../salesApi'
import { cartPath, newOrderPath, returnToParam } from '../salesPaths'
import { CartPanel } from './CartPanel'
import { DeviceSaveWarning } from './DeviceSaveWarning'
import { orderTitleOf } from './orderTitle'
import { usePaymentOptions, useSalesCatalog } from './salesQueries'
import { useDraftOrder } from './useDraftOrder'
import { useLineEditing } from './useLineEditing'
import { useSaveDraft } from './useSaveDraft'
import './sales.css'

// M03 → M11 rồi lưu: quay về đúng đơn đang nhập (F09, mục 3.3)
const returnToOrderParam = `${returnToParam}=${encodeURIComponent(newOrderPath)}`

/** M03: chọn hàng nhanh; máy tính có giỏ hàng M04 luôn hiện bên phải. */
export function NewOrderPage() {
  const { draft, isResumeChoicePending } = useDraftOrder()
  const catalogQuery = useSalesCatalog()
  // Giữ sẵn bản sao trên máy: mất mạng trước khi mở M06 lần đầu vẫn thu tiền được (mục 4.10)
  usePaymentOptions()

  if (draft === null) {
    return <p className="screen-state">Đang mở đơn...</p>
  }
  if (isResumeChoicePending) {
    return <ResumeChoice draft={draft} />
  }

  return (
    <ScreenStateView
      state={queryScreenState(catalogQuery)}
      emptyMessage=""
      onRetry={() => {
        void catalogQuery.refetch()
      }}
    >
      {(catalog) => <NewOrder draft={draft} catalog={catalog} />}
    </ScreenStateView>
  )
}

function NewOrder({ draft, catalog }: { draft: DraftOrder; catalog: SalesCatalog }) {
  const { dispatch } = useDraftOrder()
  const lineEditing = useLineEditing()
  const [isClosing, setIsClosing] = useState(false)

  function add(product: SalesProduct) {
    // Nhập giá khi bán: mở M05 để nhập giá và nội dung công việc (4.2)
    if (product.requiresPriceAtSale) {
      lineEditing.openNewLine(product)
      return
    }
    dispatch({ type: 'addProduct', product, key: crypto.randomUUID() })
  }

  return (
    <div className="new-order-layout">
      <div className="new-order-picker">
        <DeviceSaveWarning />
        <NewOrderHeader
          title={draft.saved ? orderTitleOf(draft) : 'Tạo đơn hàng'}
          onClose={() => {
            setIsClosing(true)
          }}
          draft={draft}
        />
        {isClosing && (
          <CloseOrderPrompt
            draft={draft}
            onStay={() => {
              setIsClosing(false)
            }}
          />
        )}
        <ProductPicker
          catalog={catalog}
          draft={draft}
          onAdd={add}
          onOpenLine={(productId) => {
            const line = draft.lines.find((candidate) => candidate.productId === productId)
            if (line) {
              lineEditing.openLine(line)
            }
          }}
        />
        <CartBar draft={draft} />
      </div>
      <aside className="new-order-cart">
        <CartPanel
          draft={draft}
          onEditLine={lineEditing.openLine}
          showAddMore={false}
          title={orderTitleOf(draft)}
        />
      </aside>
      {lineEditing.sheets}
    </div>
  )
}

function NewOrderHeader({
  title,
  draft,
  onClose,
}: {
  title: string
  draft: DraftOrder
  onClose: () => void
}) {
  const { user } = useSession()
  const navigate = useNavigate()
  return (
    <div className="new-order-header">
      <button
        type="button"
        className="icon-button-plain"
        aria-label="Đóng đơn"
        onClick={() => {
          // Đơn trống: thoát ngay (M03)
          if (draft.lines.length === 0) {
            void navigate('/')
            return
          }
          onClose()
        }}
      >
        <CloseIcon />
      </button>
      <PageHeading title={title} />
      <PageHeaderStatusSlot />
      {canManageCarWash(user.role) && (
        <Link
          className="icon-button-plain"
          to={`/categories?${returnToOrderParam}`}
          aria-label="Quản lý danh mục"
        >
          <SettingsIcon />
        </Link>
      )}
    </div>
  )
}

/** ✕ khi đơn có hàng: Lưu tạm / Bỏ đơn / Ở lại (M03). */
function CloseOrderPrompt({ draft, onStay }: { draft: DraftOrder; onStay: () => void }) {
  const { startNewOrder } = useDraftOrder()
  const saveDraft = useSaveDraft()
  const navigate = useNavigate()
  const isOnline = useOnlineStatus()
  // Lưu tạm cần máy chủ: mất mạng thì mờ như ở M04
  const canSave = priceDraft(draft).ok && isOnline
  return (
    <ConfirmPanel label="Đóng đơn đang nhập" question="Đơn đang có hàng. Bạn muốn làm gì?">
      {saveDraft.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(saveDraft.error)}
        </p>
      )}
      <div className="confirm-actions">
        <button
          type="button"
          className="button"
          disabled={!canSave || saveDraft.isPending}
          onClick={() => {
            saveDraft.mutate()
          }}
        >
          {saveDraft.isPending ? 'Đang lưu...' : 'Lưu tạm'}
        </button>
        <button
          type="button"
          className="button button-danger"
          onClick={() => {
            startNewOrder()
            void navigate('/')
          }}
        >
          Bỏ đơn
        </button>
        <button type="button" className="button" onClick={onStay}>
          Ở lại
        </button>
      </div>
    </ConfirmPanel>
  )
}

/** Có đơn đang nhập từ lần trước: Tiếp tục hoặc Bỏ và tạo đơn mới (mục 3.3). */
function ResumeChoice({ draft }: { draft: DraftOrder }) {
  const { resume, startNewOrder } = useDraftOrder()
  return (
    <div className="resume-choice">
      <PageHeader title="Đơn đang nhập" />
      <p>
        Bạn đang có đơn {draft.saved ? draft.saved.orderCode : 'chưa lưu'} với {draft.lines.length}{' '}
        dòng hàng.
        {draft.saved && ' Bỏ đơn trên máy này thì đơn lưu tạm vẫn còn ở Đơn hàng, tab Đang chờ.'}
      </p>
      <div className="confirm-actions">
        <button type="button" className="button" onClick={startNewOrder}>
          Bỏ và tạo đơn mới
        </button>
        <button type="button" className="button-primary" onClick={resume}>
          Tiếp tục đơn đang nhập
        </button>
      </div>
    </div>
  )
}

interface ProductPickerProps {
  catalog: SalesCatalog
  draft: DraftOrder
  onAdd: (product: SalesProduct) => void
  onOpenLine: (productId: number) => void
}

/** Tìm kiếm → tab danh mục cha → nút danh mục con → danh sách hàng hoá (M03). */
function ProductPicker({ catalog, draft, onAdd, onOpenLine }: ProductPickerProps) {
  const { user } = useSession()
  const [search, setSearch] = useState('')
  const [selection, setSelection] = useState<CategorySelection>({ parentId: null, childId: null })
  const products = visibleProducts(catalog, selection, search)
  const children = childCategories(catalog, selection.parentId)
  const quantityByProduct = selectedQuantities(draft)
  const isOwner = canManageCarWash(user.role)
  const addProductLink = `/products/new?${returnToOrderParam}${
    (selection.childId ?? selection.parentId)
      ? `&categoryId=${String(selection.childId ?? selection.parentId)}`
      : ''
  }`

  return (
    <>
      <div className="new-order-filters">
        <div className="search-field">
          <SearchIcon />
          <label className="visually-hidden" htmlFor="sales-search">
            Tìm hàng hoá
          </label>
          <input
            id="sales-search"
            className="text-input"
            type="search"
            value={search}
            placeholder="Tìm tên hoặc mã hàng hoá"
            autoComplete="off"
            onChange={(event) => {
              setSearch(event.target.value)
            }}
          />
        </div>
        <div
          ref={scrollHorizontallyWithWheel}
          className="filter-buttons filter-scroll"
          role="group"
          aria-label="Danh mục"
        >
          <CategoryButton
            label="Tất cả"
            isPressed={selection.parentId === null}
            onClick={() => {
              setSelection({ parentId: null, childId: null })
            }}
          />
          {parentCategories(catalog).map((category) => (
            <CategoryButton
              key={category.id}
              label={category.name}
              isPressed={selection.parentId === category.id}
              onClick={() => {
                setSelection({ parentId: category.id, childId: null })
              }}
            />
          ))}
        </div>
        {children.length > 0 && (
          <div
            ref={scrollHorizontallyWithWheel}
            className="filter-buttons filter-scroll"
            role="group"
            aria-label="Danh mục con"
          >
            <CategoryButton
              label="Tất cả"
              isPressed={selection.childId === null}
              onClick={() => {
                setSelection({ ...selection, childId: null })
              }}
            />
            {children.map((child) => (
              <CategoryButton
                key={child.id}
                label={child.name}
                isPressed={selection.childId === child.id}
                onClick={() => {
                  setSelection({ ...selection, childId: child.id })
                }}
              />
            ))}
          </div>
        )}
      </div>
      {products.length === 0 ? (
        <div className="screen-state">
          <p>{search.trim() === '' ? 'Chưa có hàng hoá' : `Không tìm thấy "${search.trim()}"`}</p>
        </div>
      ) : (
        <ul className="sales-products" aria-label="Hàng hoá">
          {products.map((product) => (
            <SalesProductRow
              key={product.id}
              product={product}
              selectedQuantity={quantityByProduct.get(product.id)}
              onAdd={() => {
                onAdd(product)
              }}
              onOpen={() => {
                onOpenLine(product.id)
              }}
            />
          ))}
        </ul>
      )}
      {isOwner && (
        <Link className="button full-width" to={addProductLink}>
          + Thêm mới hàng hoá
        </Link>
      )}
    </>
  )
}

function CategoryButton({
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

interface SalesProductRowProps {
  product: SalesProduct
  selectedQuantity: string | undefined
  onAdd: () => void
  onOpen: () => void
}

/**
 * Biểu tượng, tên, nhãn giảm giá, giá (có giảm thì kèm giá gốc), đơn vị, nút + (M03). Đã chọn thì nút ghi số lượng
 * và dòng mở M05. Máy tính: mỗi hàng là một ô, bấm cả ô để thêm (CSS).
 */
function SalesProductRow({ product, selectedQuantity, onAdd, onOpen }: SalesProductRowProps) {
  const hasDiscount = product.discountedPrice !== product.salePrice
  const isSelected = selectedQuantity !== undefined && !product.requiresPriceAtSale
  const details = (
    <>
      <span className="sales-product-title">
        <span className="sales-product-name">{product.name}</span>
        {hasDiscount && <span className="discount-tag">{discountTagOf(product)}</span>}
      </span>
      <ProductPrice product={product} hasDiscount={hasDiscount} />
      {product.stockQuantity !== null && (
        <StockQuantity stockQuantity={product.stockQuantity} unit={product.unit} />
      )}
      {isSelected && (
        <span className="visually-hidden">Đã chọn {formatDecimal(selectedQuantity)}</span>
      )}
    </>
  )
  return (
    <li className={isSelected ? 'sales-product sales-product-selected' : 'sales-product'}>
      <ProductPicture product={product} />
      {isSelected ? (
        <button type="button" className="sales-product-details" onClick={onOpen}>
          {details}
        </button>
      ) : (
        <span className="sales-product-details">{details}</span>
      )}
      <button
        type="button"
        className={isSelected ? 'add-button add-button-selected' : 'add-button'}
        aria-label={`Thêm ${product.name}`}
        onClick={onAdd}
      >
        {isSelected ? (
          <span className="add-button-count">{formatDecimal(selectedQuantity)}</span>
        ) : (
          <PlusIcon />
        )}
      </button>
    </li>
  )
}

/** Giá sau giảm và đơn vị; giá gốc gạch ngang. Hàng nhập giá khi bán thì chưa có giá (4.2). */
function ProductPrice({ product, hasDiscount }: { product: SalesProduct; hasDiscount: boolean }) {
  if (product.requiresPriceAtSale) {
    return <span className="sales-product-price sales-product-enter-price">Nhập giá khi bán</span>
  }
  return (
    <span className="sales-product-price">
      <span className={hasDiscount ? 'sales-product-discounted' : undefined}>
        {formatMoney(product.discountedPrice)}
      </span>
      {product.unit && <span className="note"> / {product.unit}</span>}
      {/* Trình đọc màn hình không đọc gạch ngang nên ghi chữ "giá gốc" (C4) */}
      {hasDiscount && (
        <>
          {' '}
          <span className="visually-hidden">giá gốc</span>
          <s className="note">{formatMoney(product.salePrice)}</s>
        </>
      )}
    </span>
  )
}

/** Nhãn giảm giá mặc định của hàng: "−10%" hoặc "−10.000đ". */
function discountTagOf(product: SalesProduct): string {
  if (product.discountPercent !== null) {
    return `−${formatDecimal(product.discountPercent)}%`
  }
  return `−${formatMoney(product.discountAmount ?? 0)}`
}

/** Chưa có ảnh hàng hoá: biểu tượng theo loại (nhập giá khi bán, theo dõi kho, dịch vụ). */
function ProductPicture({ product }: { product: SalesProduct }) {
  if (product.requiresPriceAtSale) {
    return (
      <span className="sales-product-picture sales-product-picture-work" aria-hidden="true">
        <WrenchIcon />
      </span>
    )
  }
  return (
    <span className="sales-product-picture" aria-hidden="true">
      {product.stockQuantity === null ? <DropIcon /> : <BottleIcon />}
    </span>
  )
}

/** Hàng theo dõi kho: "Còn 24,5 lít"; hết hàng chữ đỏ nhưng vẫn chọn được (M03). */
function StockQuantity({ stockQuantity, unit }: { stockQuantity: string; unit: string | null }) {
  const text = `Còn ${formatStockQuantity(stockQuantity, unit)}`
  if (isOutOfStock(stockQuantity)) {
    return (
      <span className="sales-product-out-of-stock">
        Hết hàng (tồn {formatStockQuantity(stockQuantity, unit)})
      </span>
    )
  }
  return <span className="note">{text}</span>
}

/** Thanh giỏ hàng cố định dưới (M03, điện thoại): số hàng hoá, tổng, Xem đơn; chạm cả thanh để mở M04. */
function CartBar({ draft }: { draft: DraftOrder }) {
  // Đơn trống: thanh chỉ ghi 0 hàng hoá, 0đ, không giúp gì
  if (draft.lines.length === 0) {
    return null
  }
  const pricing = priceDraft(draft)
  return (
    <Link className="cart-bar sticky-action" to={cartPath}>
      <span className="cart-bar-count">{draft.lines.length}</span>
      <span className="cart-bar-total">
        <span className="cart-bar-unit">hàng hoá · </span>
        <span className="amount">{pricing.ok ? formatMoney(pricing.price.amountDue) : '–'}</span>
      </span>
      <span className="cart-bar-open">Xem đơn ›</span>
    </Link>
  )
}

function selectedQuantities(draft: DraftOrder): Map<number, string> {
  return new Map(draft.lines.map((line) => [line.productId, line.quantity]))
}
