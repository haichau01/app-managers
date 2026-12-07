import { useQuery, useQueryClient } from '@tanstack/react-query'
import { usePagedList } from '../../../shared/usePagedList'
import { productsQueryKey } from '../catalog/products/productsApi'
import { useRefreshFundEntries } from '../cashbook/useCashbook'
import {
  inventoryApi,
  inventoryQueryKey,
  stockDocumentQueryKey,
  stockDocumentsApi,
  stockListQueryKey,
  stockMovementsQueryKey,
  type StockListFilter,
} from './inventoryApi'

// Tồn đổi theo đơn bán ở máy khác: đọc lại mỗi khi mở màn
/** M23 theo trang (8.4): máy tính vừa một màn, điện thoại Xem thêm. */
export function useStockList(filter: StockListFilter) {
  return usePagedList({
    queryKey: stockListQueryKey(filter),
    fetchPage: (request, signal) => inventoryApi.listStock(filter, request, signal),
    totalCountOf: (page) => page.totalCount,
    staleTime: 0,
  })
}

/** Lịch sử nhập xuất của một hàng, mới nhất trước (F44), theo trang như M23. */
export function useStockMovements(productId: number) {
  return usePagedList({
    queryKey: stockMovementsQueryKey(productId),
    fetchPage: (request, signal) => inventoryApi.listMovements(productId, request, signal),
    totalCountOf: (page) => page.totalCount,
    staleTime: 0,
  })
}

export function useStockDocument(stockDocumentId: number) {
  return useQuery({
    queryKey: stockDocumentQueryKey(stockDocumentId),
    queryFn: ({ signal }) => stockDocumentsApi.get(stockDocumentId, signal),
  })
}

/** Ghi hay huỷ phiếu kho thì tồn, giá vốn, hàng hoá và quỹ (phiếu chi đi kèm) đều đổi: tải lại cả ba. */
export function useRefreshInventory() {
  const queryClient = useQueryClient()
  const refreshFundEntries = useRefreshFundEntries()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: inventoryQueryKey }),
      queryClient.invalidateQueries({ queryKey: productsQueryKey }),
      refreshFundEntries(),
    ])
}
