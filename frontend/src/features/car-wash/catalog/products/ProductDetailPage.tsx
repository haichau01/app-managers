import { useMutation } from '@tanstack/react-query'
import { useId, type ReactNode } from 'react'
import { PageHeader } from '../../../../shared/PageHeader'
import { Link, useNavigate } from 'react-router'
import { useSession } from '../../../auth/session'
import { canSoftDeleteProducts } from '../../../auth/userRole'
import { labelWhileSending } from '../../../../shared/form/labelWhileSending'
import { DeleteWithConfirm } from '../../../../shared/DeleteWithConfirm'
import { OfflineSaveNote } from '../../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../../shared/network/useOnlineStatus'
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
import { sourceProductParam } from './productFilters'
import { productsApi, type ProductSummary } from './productsApi'
import { productStatusLabel } from './productLabels'
import { StockTrackingControl } from './StockTrackingControl'
import { productNotFoundMessage, useProductFromRoute, useRefreshProducts } from './useProducts'
import './products.css'

/** M11, một hàng hoá: thông tin, Sửa, Ngừng bán/Bán lại, Xoá (F06). */
export function ProductDetailPage() {
  const query = useProductFromRoute()
  const state = queryScreenState(query)

  return (
    <>
      {state.kind !== 'ready' && <PageHeader back={{ to: '..', label: 'Hàng hoá' }} />}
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
  const { user } = useSession()

  return (
    <div className="product-detail">
      <PageHeader
        title={product.name}
        back={{ to: '..', label: 'Hàng hoá' }}
        actionRow={
          <>
            <Link className="button-primary" to="edit">
              Sửa
            </Link>
            <Link
              className="button"
              to={`../new?${sourceProductParam}=${String(product.id)}`}
              relative="path"
            >
              Nhân đôi
            </Link>
            <StatusControl product={product} onNotice={setNotice} />
            {/* F06: đã có lịch sử thì chỉ cấp cao nhất và quản trị xoá mềm được. Xoá đứng cuối hàng nút và luôn hỏi lại (8.3) */}
            {(!product.hasSales || canSoftDeleteProducts(user.role)) && (
              <DeleteWithConfirm
                buttonLabel="Xoá hàng hoá"
                question={
                  <>
                    Xoá hàng hoá <strong>{product.name}</strong>? Không lấy lại được.{' '}
                    {product.hasSales &&
                      'Hàng đã có lịch sử: hoá đơn và báo cáo cũ vẫn giữ nguyên. '}
                    Nếu chỉ muốn không bán nữa, hãy ngừng bán.
                  </>
                }
                remove={() =>
                  product.hasSales
                    ? productsApi.softDelete(product.id)
                    : productsApi.remove(product.id)
                }
                errorMessageOf={errorMessageOf}
                onAsk={() => {
                  setNotice('')
                }}
                onDeleted={async () => {
                  await navigate('..', {
                    relative: 'path',
                    state: {
                      notice: `Đã xoá ${product.code} ${product.name}.`,
                    } satisfies NoticeState,
                  })
                }}
              />
            )}
          </>
        }
      />
      {/* Luôn có trong trang và trống lúc mở, để trình đọc màn hình đọc câu báo mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      <ProductFacts product={product} />
      <StockCard product={product} onNotice={setNotice} />
    </div>
  )
}

/** Thông tin chia thẻ có tiêu đề, giống thẻ khách hàng (M22), để không thành một cột chữ dài. */
function ProductFacts({ product }: { product: ProductSummary }) {
  const categoriesQuery = useCategories()
  const categoryName =
    categoriesQuery.data?.find((category) => category.id === product.categoryId)?.name ?? '…'

  return (
    <>
      <FactCard title="Thông tin">
        <Fact label="Mã">{product.code}</Fact>
        <Fact label="Danh mục">{categoryName}</Fact>
        <Fact label="Đơn vị">{product.unit ?? 'Không có'}</Fact>
        <Fact label="Số lượng lẻ">{product.allowsFractionalQuantity ? 'Cho phép' : 'Không'}</Fact>
        <Fact label="Trạng thái">{productStatusLabel(product.status)}</Fact>
      </FactCard>
      <FactCard title="Giá">
        <Fact label="Giá bán">
          {formatMoney(product.salePrice)}
          {product.requiresPriceAtSale && ' (giá gợi ý, nhập giá khi bán)'}
        </Fact>
        <Fact label="Giảm giá">{discountText(product)}</Fact>
        <Fact label="Giá sau giảm">{formatMoney(product.discountedPrice)}</Fact>
        <Fact label="Giá vốn">{formatDecimal(product.costPrice)}đ</Fact>
      </FactCard>
    </>
  )
}

/** Tồn kho và nút bật, tắt theo dõi chung một thẻ, để thấy nút đổi số nào. */
function StockCard({
  product,
  onNotice,
}: {
  product: ProductSummary
  onNotice: (notice: string) => void
}) {
  return (
    <FactCard
      title="Tồn kho"
      footer={<StockTrackingControl product={product} onNotice={onNotice} />}
    >
      <Fact label="Theo dõi tồn kho">
        {product.isStockTracked
          ? `Đang theo dõi, tồn ${formatStockQuantity(product.stockQuantity, product.unit)}`
          : 'Không'}
      </Fact>
    </FactCard>
  )
}

function FactCard({
  title,
  footer,
  children,
}: {
  title: string
  footer?: ReactNode
  children: ReactNode
}) {
  const titleId = useId()
  return (
    <section className="product-card" aria-labelledby={titleId}>
      <h2 id={titleId}>{title}</h2>
      <dl className="product-facts fact-rows">{children}</dl>
      {footer}
    </section>
  )
}

function Fact({ label, children }: { label: string; children: ReactNode }) {
  return (
    <div>
      <dt>{label}</dt>
      <dd>{children}</dd>
    </div>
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
