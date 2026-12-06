import { useQuery } from '@tanstack/react-query'
import { usePagedList } from '../../../shared/usePagedList'
import {
  reportsApi,
  reportsQueryKey,
  type DateRange,
  type ProductInvoiceFilter,
} from './reportsApi'

// Báo cáo đổi theo đơn bán ở máy khác: đọc lại mỗi khi mở màn
const freshEachVisit = 0

export function useCategoryReport(range: DateRange) {
  return useQuery({
    queryKey: [...reportsQueryKey, 'categories', range],
    queryFn: ({ signal }) => reportsApi.categories(range, signal),
    staleTime: freshEachVisit,
  })
}

export function useProductReport(range: DateRange, categoryId: number | null, search: string) {
  return useQuery({
    queryKey: [...reportsQueryKey, 'products', range, categoryId, search],
    queryFn: ({ signal }) => reportsApi.products(range, categoryId, search, signal),
    staleTime: freshEachVisit,
  })
}

/** M17 theo trang (8.4): máy tính vừa một màn, điện thoại Xem thêm. */
export function useProductInvoices(filter: ProductInvoiceFilter) {
  return usePagedList({
    queryKey: [...reportsQueryKey, 'invoices', filter],
    fetchPage: (request, signal) => reportsApi.productInvoices(filter, request, signal),
    totalCountOf: (page) => page.totals.invoiceCount,
    staleTime: freshEachVisit,
  })
}
