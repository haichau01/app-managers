import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { paymentOptionsQueryKey } from '../sales/salesApi'
import {
  balancesQueryKey,
  cashbookApi,
  fundEntriesQueryKey,
  fundEntryListQueryKey,
  fundEntryQueryKey,
  fundsQueryKey,
  paymentMethodsQueryKey,
  type FundEntryListFilter,
} from './cashbookApi'

export function useFunds() {
  return useQuery({ queryKey: fundsQueryKey, queryFn: ({ signal }) => cashbookApi.funds(signal) })
}

// Số dư, giao dịch đổi theo đơn bán ở máy khác: đọc lại mỗi khi mở màn
export function useBalances(from: string, to: string) {
  return useQuery({
    queryKey: balancesQueryKey(from, to),
    queryFn: ({ signal }) => cashbookApi.balances(from, to, signal),
    staleTime: 0,
  })
}

/** M12: từng trang 50 dòng, bấm Xem thêm để tải trang sau (như M08). */
export function useFundEntryList(filter: FundEntryListFilter) {
  return useInfiniteQuery({
    queryKey: fundEntryListQueryKey(filter),
    queryFn: ({ pageParam, signal }) => cashbookApi.fundEntries(filter, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page * lastPage.pageSize < lastPage.totalCount ? lastPage.page + 1 : undefined,
    staleTime: 0,
  })
}

export function useFundEntry(fundEntryId: number) {
  return useQuery({
    queryKey: fundEntryQueryKey(fundEntryId),
    queryFn: ({ signal }) => cashbookApi.fundEntry(fundEntryId, signal),
  })
}

/** Ghi, huỷ phiếu hay sửa số dư ban đầu thì tải lại số dư và giao dịch. */
export function useRefreshFundEntries() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: fundsQueryKey }),
      queryClient.invalidateQueries({ queryKey: fundEntriesQueryKey }),
    ])
}

export function usePaymentMethods() {
  return useQuery({
    queryKey: paymentMethodsQueryKey,
    queryFn: ({ signal }) => cashbookApi.paymentMethods(signal),
  })
}

/** Đổi quỹ hay hình thức thì tải lại cả hai danh sách và lựa chọn ở M06, vì chúng tham chiếu nhau. */
export function useRefreshCashbook() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: fundsQueryKey }),
      queryClient.invalidateQueries({ queryKey: paymentMethodsQueryKey }),
      queryClient.invalidateQueries({ queryKey: paymentOptionsQueryKey }),
    ])
}

/** Một nút làm việc ngay (Đặt mặc định, Ngừng dùng...): gửi rồi tải lại; lỗi hiện ở chỗ người gọi. */
export function useCashbookAction<TInput>(action: (input: TInput) => Promise<void>) {
  const refresh = useRefreshCashbook()
  return useMutation({
    mutationFn: action,
    onSettled: refresh,
  })
}
