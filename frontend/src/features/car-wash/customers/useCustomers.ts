import { useQuery, useQueryClient } from '@tanstack/react-query'
import { defaultPageSize, usePagedList } from '../../../shared/usePagedList'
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

/** M21 theo trang (8.4): máy tính vừa một màn, điện thoại Xem thêm. */
export function useCustomerList(filter: CustomerListFilter) {
  return usePagedList({
    queryKey: customerListQueryKey(filter),
    fetchPage: (request, signal) => customersApi.list(filter, request, signal),
    totalCountOf: (page) => page.totalCount,
  })
}

/** Tìm khách để chọn (khách nợ ở M06): trang đầu là đủ, không thấy thì gõ thêm. */
export function useCustomerSearch(filter: CustomerListFilter) {
  return useQuery({
    queryKey: [...customerListQueryKey(filter), 'search'],
    queryFn: ({ signal }) =>
      customersApi.list(filter, { page: 1, pageSize: defaultPageSize }, signal),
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
