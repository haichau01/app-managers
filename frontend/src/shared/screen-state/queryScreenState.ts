import type { UseInfiniteQueryResult, UseQueryResult } from '@tanstack/react-query'
import type { ScreenState } from './ScreenState'

/**
 * Đổi kết quả đọc dữ liệu của TanStack Query (một lần hoặc nhiều trang) sang trạng thái màn (mục 7.0).
 * Mất mạng, không có quyền nằm trong lỗi; ScreenStateView tự tách ra.
 * Đã có dữ liệu mà lần tải lại hay lần "Xem thêm" lỗi thì vẫn hiện dữ liệu cũ: lưu xong mà mạng chập chờn
 * thì không thay màn bằng câu lỗi, kẻo người dùng tưởng chưa lưu hay mất chữ đang gõ (mục 7.0).
 * @param isEmpty Dữ liệu có được coi là trống không, ví dụ danh sách không có dòng nào.
 */
export function queryScreenState<TData>(
  query: UseQueryResult<TData> | UseInfiniteQueryResult<TData>,
  isEmpty: (data: TData) => boolean = () => false,
): ScreenState<TData> {
  if (query.data !== undefined) {
    if (isEmpty(query.data)) {
      return { kind: 'empty' }
    }
    return query.isError
      ? { kind: 'ready', data: query.data, staleSince: new Date(query.dataUpdatedAt).toISOString() }
      : { kind: 'ready', data: query.data }
  }
  if (query.isError) {
    return { kind: 'error', error: query.error }
  }
  return { kind: 'loading' }
}
