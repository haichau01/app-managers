import { Link } from 'react-router'
import { BackLink } from '../../../shared/BackLink'
import { formatDateTime } from '../../../shared/format/dateTime'
import { formatDecimal } from '../../../shared/format/money'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { productNotFoundMessage, useProductFromRoute } from '../catalog/products/useProducts'
import { formatStockQuantity } from '../common/stockQuantity'
import { orderDetailPath } from '../sales/salesPaths'
import type { StockMovement, StockMovementKind } from './inventoryApi'
import { inventoryPath, stockDocumentPath } from './inventoryPaths'
import { useStockMovements } from './useInventory'
import './inventory.css'

const movementKindLabels: Record<StockMovementKind, string> = {
  SALE: 'Bán',
  SALE_CANCELLED: 'Huỷ bán',
  PURCHASE: 'Nhập hàng',
  PURCHASE_CANCELLED: 'Huỷ nhập',
  STOCKTAKE: 'Kiểm kho',
  OPENING: 'Tồn ban đầu',
}

/** Lịch sử nhập xuất của một hàng, mới nhất trước (F44). Hàng đã tắt theo dõi vẫn xem được. */
export function StockMovementsPage() {
  const productQuery = useProductFromRoute()
  const productState = queryScreenState(productQuery)
  const title =
    productState.kind === 'ready'
      ? `Lịch sử nhập xuất: ${productState.data.name}`
      : 'Lịch sử nhập xuất'

  return (
    <div className="inventory-page">
      <BackLink to={inventoryPath} label="Tồn kho" />
      <PageHeading title={title} />
      <ScreenStateView
        state={productState}
        emptyMessage={productNotFoundMessage}
        onRetry={() => {
          void productQuery.refetch()
        }}
      >
        {(product) => <MovementList productId={product.id} unit={product.unit} />}
      </ScreenStateView>
    </div>
  )
}

function MovementList({ productId, unit }: { productId: number; unit: string | null }) {
  const listQuery = useStockMovements(productId)

  return (
    <>
      <ScreenStateView
        state={queryScreenState(listQuery, (data) =>
          data.pages.every((page) => page.items.length === 0),
        )}
        emptyMessage="Chưa có lần nhập xuất nào"
        onRetry={() => {
          void listQuery.refetch()
        }}
      >
        {(data) => (
          <ul className="inventory-rows" aria-label="Lịch sử nhập xuất">
            {data.pages
              .flatMap((page) => page.items)
              .map((movement) => (
                <li key={movement.id} className="inventory-movement">
                  <MovementRow movement={movement} unit={unit} />
                </li>
              ))}
          </ul>
        )}
      </ScreenStateView>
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

/** Giờ, loại, số lượng có dấu, tồn và giá vốn sau đó, mã hoá đơn hoặc mã phiếu. */
function MovementRow({ movement, unit }: { movement: StockMovement; unit: string | null }) {
  const isAdded = !movement.quantity.startsWith('-')
  return (
    <>
      <span className="inventory-row-name">
        {movementKindLabels[movement.kind]} {isAdded ? '+' : ''}
        {formatStockQuantity(movement.quantity, unit)}
      </span>
      <span className="note">{formatDateTime(movement.createdAt)}</span>
      <span>
        Tồn sau {formatStockQuantity(movement.stockQuantityAfter, unit)} · Giá vốn{' '}
        {formatDecimal(movement.costPriceAfter)}đ
      </span>
      <MovementSource movement={movement} />
    </>
  )
}

function MovementSource({ movement }: { movement: StockMovement }) {
  if (movement.orderId !== null) {
    return (
      <Link className="button" to={orderDetailPath(movement.orderId)}>
        Hoá đơn {movement.invoiceCode}
      </Link>
    )
  }
  if (movement.stockDocumentId !== null) {
    return (
      <Link className="button" to={stockDocumentPath(movement.stockDocumentId)}>
        Phiếu {movement.stockDocumentCode}
      </Link>
    )
  }
  return null
}
