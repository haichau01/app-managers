import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { combineScreenStates } from '../../../../shared/screen-state/combineScreenStates'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import type { ScreenState } from '../../../../shared/screen-state/ScreenState'
import type { CategorySummary } from '../categories/categoriesApi'
import { useCategories } from '../categories/useCategories'
import { productQueryKey, productsApi, productsQueryKey, type ProductSummary } from './productsApi'

/** Mọi hàng hoá, kể cả ngừng bán; tìm và lọc làm ở máy (số hàng hoá của tiệm ít). */
export function useProducts() {
  return useQuery({
    queryKey: productsQueryKey,
    queryFn: ({ signal }) => productsApi.list(signal),
  })
}

/** Hàng hoá theo `:productId` trên đường dẫn, đọc mới từ máy chủ để form sửa có giá trị mới nhất. */
export function useProductFromRoute() {
  const { productId } = useParams()
  const id = Number(productId)
  return useQuery<ProductSummary>({
    queryKey: productQueryKey(id),
    queryFn: ({ signal }) => productsApi.get(id, signal),
  })
}

/** Ghi xong thì tải lại danh sách và từng hàng hoá, để mọi trang thấy giá, trạng thái mới. */
export function useRefreshProducts() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: productsQueryKey })
}

export const productNotFoundMessage = 'Không tìm thấy hàng hoá này. Có thể máy khác vừa xoá.'

/** Hàng hoá và danh mục: danh sách, form M11 cần cả hai (tab danh mục, ô chọn danh mục, cảnh báo trùng tên). */
export interface Catalog {
  readonly products: readonly ProductSummary[]
  readonly categories: readonly CategorySummary[]
}

/** Trạng thái màn của cả hai danh sách: chỉ sẵn sàng khi đủ cả hai. */
export function useCatalog(): { state: ScreenState<Catalog>; retry: () => void } {
  const productsQuery = useProducts()
  const categoriesQuery = useCategories()
  const state = combineScreenStates(
    queryScreenState(productsQuery),
    queryScreenState(categoriesQuery),
    (products, categories) => ({ products, categories }),
  )
  const retry = () => {
    void productsQuery.refetch()
    void categoriesQuery.refetch()
  }
  return { state, retry }
}
