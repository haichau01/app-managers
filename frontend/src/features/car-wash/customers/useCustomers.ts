import { useInfiniteQuery, useQuery, useQueryClient } from '@tanstack/react-query'
import { isValidPhoneDigits } from '../common/contactRules'
import { ordersQueryKey } from '../sales/salesApi'
import {
  customerListQueryKey,
  customerQueryKey,
  customersApi,
  customersQueryKey,
  phoneMatchesQueryKey,
  type CustomerListFilter,
} from './customersApi'

/** M21: từng trang 50 khách, bấm Xem thêm để tải trang sau (như M08). */
export function useCustomerList(filter: CustomerListFilter) {
  return useInfiniteQuery({
    queryKey: customerListQueryKey(filter),
    queryFn: ({ pageParam, signal }) => customersApi.list(filter, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.page * lastPage.pageSize < lastPage.totalCount ? lastPage.page + 1 : undefined,
  })
}

// Nợ đổi theo đơn và thu nợ ở máy khác: đọc lại mỗi khi mở màn
export function useCustomer(customerId: number) {
  return useQuery({
    queryKey: customerQueryKey(customerId),
    queryFn: ({ signal }) => customersApi.get(customerId, signal),
    staleTime: 0,
  })
}

/** Khách khác cùng số điện thoại; số chưa đúng 9–11 chữ số thì không hỏi (M21). */
export function usePhoneMatches(phoneDigits: string, exceptCustomerId: number | null) {
  return useQuery({
    queryKey: phoneMatchesQueryKey(phoneDigits, exceptCustomerId),
    queryFn: ({ signal }) => customersApi.phoneMatches(phoneDigits, exceptCustomerId, signal),
    enabled: isValidPhoneDigits(phoneDigits),
  })
}

/** Đổi khách hay nợ thì tải lại khách và đơn (M09 có nút Thu nợ theo nợ còn lại). */
export function useRefreshCustomers() {
  const queryClient = useQueryClient()
  return () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: customersQueryKey }),
      queryClient.invalidateQueries({ queryKey: ordersQueryKey }),
    ])
}
