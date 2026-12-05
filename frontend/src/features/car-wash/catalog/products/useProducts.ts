import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import type { ScreenState } from '../../../../shared/screen-state/ScreenState'
import type { CategorySummary } from '../categories/categoriesApi'
import { useCategories } from '../categories/useCategories'
import { productQueryKey, productsApi, productsQueryKey, type ProductSummary } from './productsApi'

/** Mọi sản phẩm, kể cả ngừng bán; tìm và lọc làm ở máy (số sản phẩm của tiệm ít). */
export function useProducts() {
  return useQuery({
    queryKey: productsQueryKey,
    queryFn: ({ signal }) => productsApi.list(signal),
  })
}

/** Sản phẩm theo `:productId` trên đường dẫn, đọc mới từ máy chủ để form sửa có giá trị mới nhất. */
export function useProductFromRoute() {
  const { productId } = useParams()
  const id = Number(productId)
  return useQuery<ProductSummary>({
    queryKey: productQueryKey(id),
    queryFn: ({ signal }) => productsApi.get(id, signal),
  })
}

/** Ghi xong thì tải lại danh sách và từng sản phẩm, để mọi trang thấy giá, trạng thái mới. */
export function useRefreshProducts() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: productsQueryKey })
}

export const productNotFoundMessage = 'Không tìm thấy sản phẩm này. Có thể máy khác vừa xoá.'

/** Sản phẩm và thư mục: danh sách, form M11 cần cả hai (tab thư mục, ô chọn thư mục, cảnh báo trùng tên). */
export interface Catalog {
  readonly products: readonly ProductSummary[]
  readonly categories: readonly CategorySummary[]
}

/** Trạng thái màn của cả hai danh sách: chỉ sẵn sàng khi đủ cả hai. */
export function useCatalog(): { state: ScreenState<Catalog>; retry: () => void } {
  const productsQuery = useProducts()
  const categoriesQuery = useCategories()
  const productsState = queryScreenState(productsQuery)
  const categoriesState = queryScreenState(categoriesQuery)
  const retry = () => {
    void productsQuery.refetch()
    void categoriesQuery.refetch()
  }

  if (productsState.kind !== 'ready') {
    return { state: productsState, retry }
  }
  if (categoriesState.kind !== 'ready') {
    return { state: categoriesState, retry }
  }
  return {
    state: {
      kind: 'ready',
      data: { products: productsState.data, categories: categoriesState.data },
    },
    retry,
  }
}
