import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { paymentOptionsQueryKey } from '../sales/salesApi'
import { cashbookApi, fundsQueryKey, paymentMethodsQueryKey } from './cashbookApi'

export function useFunds() {
  return useQuery({ queryKey: fundsQueryKey, queryFn: ({ signal }) => cashbookApi.funds(signal) })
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
