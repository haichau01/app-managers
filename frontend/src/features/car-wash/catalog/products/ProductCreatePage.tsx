import { useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { PageHeader } from '../../../../shared/PageHeader'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { newOrderPath, returnToParam } from '../../sales/salesPaths'
import { categoryIdParam, sourceProductParam } from './productFilters'
import {
  duplicateProductForm,
  emptyProductForm,
  toProductRequest,
  type ProductFormValues,
} from './productFormValues'
import { ProductForm, type ProductSaveAction } from './ProductForm'
import { productsApi } from './productsApi'
import { ProductStatusField } from './ProductStatusField'
import { useCatalog, useRefreshProducts, type Catalog } from './useProducts'

/** M11: Thêm mới hàng hoá (F05), hoặc nhân đôi một hàng hoá đã có. Danh mục tự điền danh mục đang mở (5.2). */
export function ProductCreatePage() {
  const { state, retry } = useCatalog()
  const [searchParams] = useSearchParams()

  return (
    <>
      {opensFromOrder(searchParams) ? (
        <PageHeader title="Thêm mới hàng hoá" back={{ to: newOrderPath, label: 'Đơn đang nhập' }} />
      ) : (
        <PageHeader title="Thêm mới hàng hoá" back={{ to: '..', label: 'Hàng hoá' }} />
      )}
      <ScreenStateView state={state} emptyMessage="" onRetry={retry}>
        {(catalog) => <ProductCreateForm catalog={catalog} />}
      </ScreenStateView>
    </>
  )
}

function ProductCreateForm({ catalog }: { catalog: Catalog }) {
  const navigate = useNavigate()
  const refreshProducts = useRefreshProducts()
  const [searchParams] = useSearchParams()
  const [lastAdded, setLastAdded] = useState('')
  const sourceProductId = Number(searchParams.get(sourceProductParam))
  const sourceProduct = catalog.products.find((product) => product.id === sourceProductId)

  /** @returns "SP000017 Tên" để báo người dùng. */
  async function create(values: ProductFormValues): Promise<string> {
    const created = await productsApi.create(toProductRequest(values), values.status)
    await refreshProducts()
    return `${created.code} ${values.name.trim()}`
  }

  const actions: ProductSaveAction[] = [
    {
      label: 'Lưu',
      pendingLabel: 'Đang lưu…',
      isPrimary: true,
      save: async (values) => {
        const added = await create(values)
        const notice = { notice: `Đã thêm ${added}.` } satisfies NoticeState
        // F09: mở từ M03 thì quay về đơn đang nhập; M03 đọc lại danh mục nên hàng hoá mới hiện ngay
        if (opensFromOrder(searchParams)) {
          await navigate(newOrderPath, { state: notice })
          return null
        }
        // Về danh sách, giữ danh mục đang lọc
        await navigate(
          { pathname: '..', search: searchParams.toString() },
          { relative: 'path', state: notice },
        )
        return null
      },
    },
    {
      label: 'Lưu và thêm tiếp',
      pendingLabel: 'Đang lưu…',
      isPrimary: false,
      save: async (values) => {
        setLastAdded(await create(values))
        // M11: form trống, giữ danh mục
        return emptyProductForm(values.categoryId)
      },
    },
  ]

  return (
    <>
      <p className="form-success" role="status">
        {lastAdded && `Đã thêm ${lastAdded}. Nhập hàng hoá tiếp theo.`}
      </p>
      <ProductForm
        idPrefix="new-product"
        initialValues={
          sourceProduct === undefined
            ? emptyProductForm(categoryIdParam(searchParams, catalog.categories))
            : duplicateProductForm(sourceProduct)
        }
        categories={catalog.categories}
        products={catalog.products}
        actions={actions}
        renderExtraFields={(values, onChange) => (
          <ProductStatusField values={values} onChange={onChange} />
        )}
      />
    </>
  )
}

// Chỉ nhận đúng đường dẫn đã biết, không chuyển tới trang bất kỳ ghi trong địa chỉ
function opensFromOrder(searchParams: URLSearchParams): boolean {
  return searchParams.get(returnToParam) === newOrderPath
}
