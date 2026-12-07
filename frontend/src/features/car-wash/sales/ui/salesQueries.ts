import { useQuery, useQueryClient } from '@tanstack/react-query'
import {
  fetchWithDeviceCopy,
  paymentOptionsCopy,
  salesCatalogCopy,
} from '../infrastructure/salesDeviceCopy'
import { usePagedList } from '../../../../shared/usePagedList'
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
    queryFn: ({ signal }) => fetchWithDeviceCopy(salesCatalogCopy, () => salesApi.catalog(signal)),
    staleTime: 0,
  })
}

export function usePaymentOptions() {
  return useQuery({
    queryKey: paymentOptionsQueryKey,
    queryFn: ({ signal }) =>
      fetchWithDeviceCopy(paymentOptionsCopy, () => salesApi.paymentOptions(signal)),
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

/** M08 theo trang (8.4): máy tính vừa một màn, điện thoại Xem thêm. */
export function useOrderList(filter: OrderListFilter) {
  return usePagedList({
    queryKey: orderListQueryKey(filter),
    fetchPage: (request, signal) => salesApi.list(filter, request, signal),
    totalCountOf: (page) => page.summary.count,
  })
}

/** Chỉ cần số đơn (nhãn "Đang chờ (2)"): xin trang một dòng cho nhẹ. */
export function useOrderCount(filter: OrderListFilter) {
  return useQuery({
    queryKey: [...orderListQueryKey(filter), 'count'],
    queryFn: ({ signal }) => salesApi.list(filter, { page: 1, pageSize: 1 }, signal),
    select: (page) => page.summary.count,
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
