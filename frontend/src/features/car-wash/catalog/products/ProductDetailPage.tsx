import { useMutation } from '@tanstack/react-query'
import { Link, useNavigate } from 'react-router'
import { labelWhileSending } from '../../../../shared/form/labelWhileSending'
import { BackLink } from '../../../../shared/BackLink'
import { DeleteWithConfirm } from '../../../../shared/DeleteWithConfirm'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
import { PageHeading } from '../../../../shared/PageHeading'
import { errorMessageOf } from '../../../../shared/api/errorMessages'
import { formatDecimal, formatMoney } from '../../../../shared/format/money'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import {
  useNoticeFromPreviousPage,
  type NoticeState,
} from '../../../../shared/useNoticeFromPreviousPage'
import { formatStockQuantity } from '../../common/stockQuantity'
import { useCategories } from '../categories/useCategories'
import { productsApi, type ProductSummary } from './productsApi'
import { productStatusLabel } from './productLabels'
import { StockTrackingControl } from './StockTrackingControl'
import { productNotFoundMessage, useProductFromRoute, useRefreshProducts } from './useProducts'
import './products.css'

/** M11, một hàng hoá: thông tin, Sửa, Ngừng bán/Bán lại, Xoá khi chưa có trong đơn nào (F06). */
export function ProductDetailPage() {
  const query = useProductFromRoute()
  const state = queryScreenState(query)
  // Tiêu đề có tên để trình đọc màn hình và tên tab nói đang xem hàng hoá nào
  const title = state.kind === 'ready' ? `Hàng hoá: ${state.data.name}` : 'Hàng hoá'

  return (
    <>
      <BackLink to=".." label="Hàng hoá" />
      <PageHeading title={title} />
      <ScreenStateView
        state={state}
        emptyMessage={productNotFoundMessage}
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(product) => <ProductDetail product={product} />}
      </ScreenStateView>
    </>
  )
}

function ProductDetail({ product }: { product: ProductSummary }) {
  const navigate = useNavigate()
  const [notice, setNotice] = useNoticeFromPreviousPage()

  return (
    <div className="product-detail">
      <ProductFacts product={product} />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      {/* F06: đã có trong đơn thì chỉ ngừng bán. Xoá đặt trên các nút khác, xa nút chính Sửa ở cuối trang, để khó bấm nhầm (8.3) */}
      {!product.hasSales && (
        <DeleteWithConfirm
          buttonLabel="Xoá hàng hoá"
          question={
            <>
              Xoá hàng hoá <strong>{product.name}</strong>? Không lấy lại được. Nếu chỉ muốn không
              bán nữa, hãy ngừng bán.
            </>
          }
          remove={() => productsApi.remove(product.id)}
          errorMessageOf={errorMessageOf}
          onAsk={() => {
            setNotice('')
          }}
          onDeleted={async () => {
            await navigate('..', {
              relative: 'path',
              state: { notice: `Đã xoá ${product.code} ${product.name}.` } satisfies NoticeState,
            })
          }}
        />
      )}
      <StatusControl product={product} onNotice={setNotice} />
      <StockTrackingControl product={product} onNotice={setNotice} />
      <Link className="button-primary full-width sticky-action" to="edit">
        Sửa
      </Link>
    </div>
  )
}

function ProductFacts({ product }: { product: ProductSummary }) {
  const categoriesQuery = useCategories()
  const categoryName =
    categoriesQuery.data?.find((category) => category.id === product.categoryId)?.name ?? '…'

  return (
    <dl className="product-facts">
      <dt>Mã</dt>
      <dd>{product.code}</dd>
      <dt>Danh mục</dt>
      <dd>{categoryName}</dd>
      <dt>Giá bán</dt>
      <dd>
        {formatMoney(product.salePrice)}
        {product.requiresPriceAtSale && ' (giá gợi ý, nhập giá khi bán)'}
      </dd>
      <dt>Giảm giá</dt>
      <dd>{discountText(product)}</dd>
      <dt>Giá sau giảm</dt>
      <dd>{formatMoney(product.discountedPrice)}</dd>
      <dt>Đơn vị</dt>
      <dd>{product.unit ?? 'Không có'}</dd>
      <dt>Số lượng lẻ</dt>
      <dd>{product.allowsFractionalQuantity ? 'Cho phép' : 'Không'}</dd>
      <dt>Theo dõi tồn kho</dt>
      <dd>
        {product.isStockTracked
          ? `Đang theo dõi, tồn ${formatStockQuantity(product.stockQuantity, product.unit)}`
          : 'Không'}
      </dd>
      <dt>Giá vốn</dt>
      <dd>{formatDecimal(product.costPrice)}đ</dd>
      <dt>Trạng thái</dt>
      <dd>{productStatusLabel(product.status)}</dd>
    </dl>
  )
}

function discountText(product: ProductSummary): string {
  if (product.discountType === 'AMOUNT') {
    return formatMoney(product.discountAmount ?? 0)
  }
  if (product.discountType === 'PERCENT') {
    return `${formatDecimal(product.discountPercent ?? '0')}%`
  }
  return 'Không giảm'
}

/** Ngừng bán: không hiện ở màn bán hàng, vẫn có trong báo cáo cũ (F06). */
function StatusControl({
  product,
  onNotice,
}: {
  product: ProductSummary
  onNotice: (notice: string) => void
}) {
  const refreshProducts = useRefreshProducts()
  const isOnSale = product.status === 'ON_SALE'
  const isOnline = useOnlineStatus()

  const change = useMutation({
    mutationFn: () =>
      isOnSale ? productsApi.discontinue(product.id) : productsApi.resume(product.id),
    onSuccess: async () => {
      await refreshProducts()
      onNotice(isOnSale ? 'Đã ngừng bán.' : 'Đã bán lại.')
    },
  })

  return (
    <div className="product-status-control">
      <button
        type="button"
        className="button full-width"
        disabled={!isOnline || change.isPending}
        onClick={() => {
          onNotice('')
          change.mutate()
        }}
      >
        {labelWhileSending(change.isPending, isOnSale ? 'Ngừng bán' : 'Bán lại')}
      </button>
      <OfflineSaveNote isOnline={isOnline} />
      <p className="note">Hàng hoá ngừng bán không hiện ở màn bán hàng, vẫn có trong báo cáo cũ.</p>
      <p className="form-error" role="alert">
        {change.isError ? errorMessageOf(change.error) : ''}
      </p>
    </div>
  )
}
