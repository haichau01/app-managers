import { useQuery, useQueryClient } from '@tanstack/react-query'
import {
  customerListQueryKey,
  customerQueryKey,
  customersApi,
  customersQueryKey,
} from './customersApi'

export function useCustomerList(search: string) {
  return useQuery({
    queryKey: customerListQueryKey(search),
    queryFn: ({ signal }) => customersApi.list(search, signal),
  })
}

export function useCustomer(customerId: number) {
  return useQuery({
    queryKey: customerQueryKey(customerId),
    queryFn: ({ signal }) => customersApi.get(customerId, signal),
  })
}

export function useRefreshCustomers() {
  const queryClient = useQueryClient()
  return () => queryClient.invalidateQueries({ queryKey: customersQueryKey })
}
