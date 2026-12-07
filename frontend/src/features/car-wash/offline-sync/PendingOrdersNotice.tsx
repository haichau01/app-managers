import { useQuery } from '@tanstack/react-query'
import { Link } from 'react-router'
import { offlineSyncApi, pendingOrderCountQueryKey } from './offlineSyncApi'
import { pendingOrdersPath } from './offlineSyncPaths'
import './offlineSync.css'

/** M02 của chủ tiệm: số đơn chờ xử lý, chạm để mở M25 tab Chờ xử lý. Không có đơn thì không hiện. */
export function PendingOrdersNotice() {
  const countQuery = useQuery({
    queryKey: pendingOrderCountQueryKey,
    queryFn: ({ signal }) => offlineSyncApi.pendingOrderCount(signal),
    staleTime: 0,
  })
  if (countQuery.data === undefined || countQuery.data === 0) {
    return null
  }
  return (
    <Link className="button full-width sync-warning" to={pendingOrdersPath}>
      {countQuery.data} đơn bán lúc mất mạng cần xử lý ›
    </Link>
  )
}
