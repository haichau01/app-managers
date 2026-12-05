import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate, useSearchParams } from 'react-router'
import { BackLink } from '../../../../shared/BackLink'
import { PageHeading } from '../../../../shared/PageHeading'
import { ScreenStateView } from '../../../../shared/screen-state/ScreenStateView'
import type { NoticeState } from '../../../../shared/useNoticeFromPreviousPage'
import { categoryIdParam } from './productFilters'
import { emptyProductForm, toProductRequest, type ProductFormValues } from './productFormValues'
import { ProductForm, type ProductSaveAction } from './ProductForm'
import { productsApi, productsQueryKey } from './productsApi'
import { ProductStatusField } from './ProductStatusField'
import { useCatalog, type Catalog } from './useProducts'

/** M11: Thêm mới sản phẩm (F05). Thư mục tự điền thư mục đang mở (5.2). */
export function ProductCreatePage() {
  const { state, retry } = useCatalog()

  return (
    <>
      <BackLink to=".." label="Sản phẩm" />
      <PageHeading title="Thêm mới sản phẩm" />
      <ScreenStateView state={state} emptyMessage="" onRetry={retry}>
        {(catalog) => <ProductCreateForm catalog={catalog} />}
      </ScreenStateView>
    </>
  )
}

function ProductCreateForm({ catalog }: { catalog: Catalog }) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [searchParams] = useSearchParams()
  const [lastAdded, setLastAdded] = useState('')

  /** @returns "SP000017 Tên" để báo người dùng. */
  async function create(values: ProductFormValues): Promise<string> {
    const created = await productsApi.create(toProductRequest(values), values.status)
    await queryClient.invalidateQueries({ queryKey: productsQueryKey })
    return `${created.code} ${values.name.trim()}`
  }

  const actions: ProductSaveAction[] = [
    {
      label: 'Lưu',
      pendingLabel: 'Đang lưu…',
      isPrimary: true,
      save: async (values) => {
        const added = await create(values)
        // Về danh sách, giữ thư mục đang lọc
        await navigate(
          { pathname: '..', search: searchParams.toString() },
          { relative: 'path', state: { notice: `Đã thêm ${added}.` } satisfies NoticeState },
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
        // M11: form trống, giữ thư mục
        return emptyProductForm(values.categoryId)
      },
    },
  ]

  return (
    <>
      <p className="form-success" role="status">
        {lastAdded && `Đã thêm ${lastAdded}. Nhập sản phẩm tiếp theo.`}
      </p>
      <ProductForm
        idPrefix="new-product"
        initialValues={emptyProductForm(categoryIdParam(searchParams, catalog.categories))}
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
