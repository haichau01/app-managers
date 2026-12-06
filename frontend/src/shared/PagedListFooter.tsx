import { Pagination } from './Pagination'
import type { PagedList } from './usePagedList'

interface PagedListFooterProps {
  list: Pick<PagedList<never>, 'pagination' | 'loadMore'>
  /** Tên thứ đang đếm, như "khách", cho câu "Đang xem 1–20 trong 120 khách". */
  itemName: string
}

/** Cuối danh sách theo trang (8.4): máy tính thanh chuyển trang, điện thoại nút Xem thêm. */
export function PagedListFooter({ list, itemName }: PagedListFooterProps) {
  if (list.pagination) {
    return <Pagination {...list.pagination} itemName={itemName} />
  }
  if (!list.loadMore) {
    return null
  }
  const { isLoading, load } = list.loadMore
  return (
    <button type="button" className="button full-width" disabled={isLoading} onClick={load}>
      {isLoading ? 'Đang tải...' : 'Xem thêm'}
    </button>
  )
}
