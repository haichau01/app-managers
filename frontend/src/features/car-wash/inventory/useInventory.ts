import { useInfiniteQuery, useQuery, useQueryClient } from '@tanstack/react-query'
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

interface Paged {
  readonly page: number
  readonly pageSize: number
  readonly totalCount: number
}

function nextPageOf(lastPage: Paged): number | undefined {
  return lastPage.page * lastPage.pageSize < lastPage.totalCount ? lastPage.page + 1 : undefined
}

// Tồn đổi theo đơn bán ở máy khác: đọc lại mỗi khi mở màn
/** M23: từng trang 50 hàng, Xem thêm để tải trang sau (như M08). */
export function useStockList(filter: StockListFilter) {
  return useInfiniteQuery({
    queryKey: stockListQueryKey(filter),
    queryFn: ({ pageParam, signal }) => inventoryApi.listStock(filter, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: nextPageOf,
    staleTime: 0,
  })
}

/** Lịch sử nhập xuất của một hàng, mới nhất trước (F44). */
export function useStockMovements(productId: number) {
  return useInfiniteQuery({
    queryKey: stockMovementsQueryKey(productId),
    queryFn: ({ pageParam, signal }) => inventoryApi.listMovements(productId, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: nextPageOf,
    staleTime: 0,
  })
}

export function useStockDocument(stockDocumentId: number) {
  return useQuery({
    queryKey: stockDocumentQueryKey(stockDocumentId),
    queryFn: ({ signal }) => stockDocumentsApi.get(stockDocumentId, signal),
  })
}

/** Ghi hay huỷ phiếu kho thì tồn, giá vốn, sản phẩm và quỹ (phiếu chi đi kèm) đều đổi: tải lại cả ba. */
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
