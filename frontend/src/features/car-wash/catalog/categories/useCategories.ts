import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useParams } from 'react-router'
import { queryScreenState } from '../../../../shared/screen-state/queryScreenState'
import type { ScreenState } from '../../../../shared/screen-state/ScreenState'
import { categoriesApi, categoriesQueryKey, type CategorySummary } from './categoriesApi'
import { toCategoryRows, type CategoryRow } from './categoryTree'

/** Mọi danh mục; trang chi tiết lấy một danh mục từ đây vì máy chủ không có API riêng cho một danh mục. */
export function useCategories() {
  return useQuery({
    queryKey: categoriesQueryKey,
    queryFn: ({ signal }) => categoriesApi.list(signal),
  })
}

/** Ghi xong thì tải lại danh sách để mọi trang thấy thứ tự, tên mới. */
export function useRefreshCategories() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: categoriesQueryKey })
}

export interface CategoryOnRoute {
  readonly row: CategoryRow
  readonly categories: readonly CategorySummary[]
}

/** Danh mục theo `:categoryId` trên đường dẫn. Không có thì là trạng thái trống ("không tìm thấy"). */
export function useCategoryFromRoute(): { state: ScreenState<CategoryOnRoute>; retry: () => void } {
  const { categoryId } = useParams()
  const query = useCategories()
  const listState = queryScreenState(query)
  const retry = () => {
    void query.refetch()
  }

  if (listState.kind !== 'ready') {
    return { state: listState, retry }
  }

  const row = toCategoryRows(listState.data).find(
    (candidate) => String(candidate.category.id) === categoryId,
  )
  return {
    state: row ? { kind: 'ready', data: { row, categories: listState.data } } : { kind: 'empty' },
    retry,
  }
}

export const categoryNotFoundMessage = 'Không tìm thấy danh mục này. Có thể máy khác vừa xoá.'
