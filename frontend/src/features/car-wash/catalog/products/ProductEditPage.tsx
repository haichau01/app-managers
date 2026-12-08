import { useNavigate } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { PageHeading } from '../../../../shared/PageHeading'
import { combineScreenStates } from '../../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { changesSellingPrice, productFormFrom, toProductRequest } from './productFormValues'
import { ProductForm, type ProductSaveAction } from './ProductForm'
import { productsApi, type ProductSummary } from './productsApi'
import {
  productNotFoundMessage,
  useCatalog,
  useProductFromRoute,
  useRefreshProducts,
  type Catalog,
} from './useProducts'

/** M11: sửa hàng hoá. Đổi giá chỉ áp dụng cho đơn thêm từ bây giờ (B9). */
export function ProductEditPage() {
  const productQuery = useProductFromRoute()
  const { state: catalogState, retry } = useCatalog()
  // Form sửa cần hàng hoá (đọc mới) và danh sách danh mục, hàng hoá
  const state = combineScreenStates(
    queryScreenState(productQuery),
    catalogState,
    (product, catalog) => ({
      product,
      catalog,
    }),
  )

  return (
    <>
      <BackLink to=".." label="Hàng hoá" />
      <PageHeading title="Sửa hàng hoá" />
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

function ProductEditForm({ product, catalog }: { product: ProductSummary; catalog: Catalog }) {
  const navigate = useNavigate()
  const refreshProducts = useRefreshProducts()

  const actions: ProductSaveAction[] = [
    {
      label: 'Lưu',
      pendingLabel: 'Đang lưu…',
      isPrimary: true,
      save: async (values) => {
        await productsApi.update(product.id, toProductRequest(values))
        await refreshProducts()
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
      isStockTracked={product.isStockTracked}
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
