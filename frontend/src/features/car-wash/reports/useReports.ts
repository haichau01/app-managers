import { useQuery } from '@tanstack/react-query'
import { usePagedList } from '../../../shared/usePagedList'
import {
  reportsApi,
  reportsQueryKey,
  type CategoryFilter,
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

export function useExpenseReport(range: DateRange) {
  return useQuery({
    queryKey: [...reportsQueryKey, 'expenses', range.from, range.to],
    queryFn: ({ signal }) => reportsApi.expenses(range, signal),
    staleTime: freshEachVisit,
  })
}

export function useProductReport(range: DateRange, category: CategoryFilter, search: string) {
  return useQuery({
    queryKey: [...reportsQueryKey, 'products', range, category, search],
    queryFn: ({ signal }) => reportsApi.products(range, category, search, signal),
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
