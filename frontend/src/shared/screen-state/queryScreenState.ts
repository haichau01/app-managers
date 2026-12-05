import type { UseInfiniteQueryResult, UseQueryResult } from '@tanstack/react-query'
import type { ScreenState } from './ScreenState'

/**
 * Đổi kết quả đọc dữ liệu của TanStack Query (một lần hoặc nhiều trang) sang trạng thái màn (mục 7.0).
 * Mất mạng, không có quyền nằm trong lỗi; ScreenStateView tự tách ra.
 * @param isEmpty Dữ liệu có được coi là trống không, ví dụ danh sách không có dòng nào.
 */
export function queryScreenState<TData>(
  query: UseQueryResult<TData> | UseInfiniteQueryResult<TData>,
  isEmpty: (data: TData) => boolean = () => false,
): ScreenState<TData> {
  if (query.isPending) {
    return { kind: 'loading' }
  }
  if (query.isError) {
    return { kind: 'error', error: query.error }
  }
  return isEmpty(query.data) ? { kind: 'empty' } : { kind: 'ready', data: query.data }
}
