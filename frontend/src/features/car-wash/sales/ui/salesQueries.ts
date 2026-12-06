import { useInfiniteQuery, useQuery, useQueryClient } from '@tanstack/react-query'
import {
  orderFundEntriesQueryKey,
  orderListQueryKey,
  orderQueryKey,
  ordersQueryKey,
  paymentOptionsQueryKey,
  salesApi,
  salesCatalogQueryKey,
  type OrderListFilter,
} from '../salesApi'

/**
 * Danh mục để bán ở M03. Đọc lại mỗi khi mở màn, để sản phẩm vừa thêm ở M11 hiện ngay (NT01, F09) và giá mới nhất
 * trước khi thêm vào đơn (6.1 quy tắc 11).
 */
export function useSalesCatalog() {
  return useQuery({
    queryKey: salesCatalogQueryKey,
    queryFn: ({ signal }) => salesApi.catalog(signal),
    staleTime: 0,
  })
}

export function usePaymentOptions() {
  return useQuery({
    queryKey: paymentOptionsQueryKey,
    queryFn: ({ signal }) => salesApi.paymentOptions(signal),
    staleTime: 0,
  })
}

export function useOrder(orderId: number) {
  return useQuery({
    queryKey: orderQueryKey(orderId),
    queryFn: ({ signal }) => salesApi.get(orderId, signal),
  })
}

export function useOrderFundEntries(orderId: number, isEnabled: boolean) {
  return useQuery({
    queryKey: orderFundEntriesQueryKey(orderId),
    queryFn: ({ signal }) => salesApi.fundEntries(orderId, signal),
    enabled: isEnabled,
  })
}

/** M08: từng trang 50 dòng; điện thoại bấm Xem thêm để tải trang sau. */
export function useOrderList(filter: OrderListFilter) {
  return useInfiniteQuery({
    queryKey: orderListQueryKey(filter),
    queryFn: ({ pageParam, signal }) => salesApi.list(filter, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page * lastPage.pageSize < lastPage.summary.count ? lastPage.page + 1 : undefined,
  })
}

/** Ghi đơn xong thì tải lại danh sách, chi tiết đơn và danh mục (giá có thể đã đổi). */
export function useRefreshSales() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: ordersQueryKey }),
      queryClient.invalidateQueries({ queryKey: salesCatalogQueryKey }),
    ])
}
