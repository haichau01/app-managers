import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { PageHeading } from '../../../../shared/PageHeading'
import type { ScreenState } from '../../../../shared/screen-state/ScreenState'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { changesSellingPrice, productFormFrom, toProductRequest } from './productFormValues'
import { ProductForm, type ProductSaveAction } from './ProductForm'
import { productsApi, productsQueryKey, type ProductSummary } from './productsApi'
import {
  productNotFoundMessage,
  useCatalog,
  useProductFromRoute,
  type Catalog,
} from './useProducts'

/** M11: sửa sản phẩm. Đổi giá chỉ áp dụng cho đơn thêm từ bây giờ (B9). */
export function ProductEditPage() {
  const productQuery = useProductFromRoute()
  const { state: catalogState, retry } = useCatalog()
  const productState = queryScreenState(productQuery)
  const state = editPageState(productState, catalogState)

  return (
    <>
      <BackLink to=".." label="Sản phẩm" />
      <PageHeading title="Sửa sản phẩm" />
      <ScreenStateView
        state={state}
        emptyMessage={productNotFoundMessage}
        onRetry={() => {
          void productQuery.refetch()
          retry()
        }}
      >
        {({ product, catalog }) => <ProductEditForm product={product} catalog={catalog} />}
      </ScreenStateView>
    </>
  )
}

/** Form sửa cần sản phẩm (đọc mới) và danh sách thư mục, sản phẩm: chỉ sẵn sàng khi đủ. */
function editPageState(
  productState: ScreenState<ProductSummary>,
  catalogState: ScreenState<Catalog>,
): ScreenState<{ product: ProductSummary; catalog: Catalog }> {
  if (productState.kind !== 'ready') {
    return productState
  }
  if (catalogState.kind !== 'ready') {
    return catalogState
  }
  return { kind: 'ready', data: { product: productState.data, catalog: catalogState.data } }
}

function ProductEditForm({ product, catalog }: { product: ProductSummary; catalog: Catalog }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()

  const actions: ProductSaveAction[] = [
    {
      label: 'Lưu',
      pendingLabel: 'Đang lưu…',
      isPrimary: true,
      save: async (values) => {
        await productsApi.update(product.id, toProductRequest(values))
        await queryClient.invalidateQueries({ queryKey: productsQueryKey })
        await navigate('..', {
          relative: 'path',
          state: { notice: `Đã lưu ${values.name.trim()}.` } satisfies NoticeState,
        })
        return null
      },
    },
  ]

  return (
    <ProductForm
      idPrefix="edit-product"
      initialValues={productFormFrom(product)}
      categories={catalog.categories}
      products={catalog.products}
      productId={product.id}
      actions={actions}
      renderNote={(values) =>
        changesSellingPrice(product, values) && (
          <p className="product-warning" role="status">
            Chỉ áp dụng khi thêm vào đơn từ bây giờ.
          </p>
        )
      }
    />
  )
}
