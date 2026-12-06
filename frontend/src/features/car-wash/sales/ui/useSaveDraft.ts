import { useMutation } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { toOrderRequest } from '../domain/draftOrder'
import { salesApi } from '../salesApi'
import { draftsListPath } from '../salesPaths'
import { useRefreshSales } from './salesQueries'
import { useDraftOrder } from './useDraftOrder'

/** Lưu tạm lên máy chủ (F14); xong thì đơn trên máy nhường chỗ cho đơn mới và về M08 tab Đang chờ. */
export function useSaveDraft() {
  const { draft, startNewOrder } = useDraftOrder()
  const refreshSales = useRefreshSales()
  const navigate = useNavigate()

  return useMutation({
    mutationFn: () => {
      if (draft === null) {
        throw new Error('Chưa đọc xong đơn trên máy')
      }
      return salesApi.saveDraft(toOrderRequest(draft))
    },
    onSuccess: async (order) => {
      startNewOrder()
      await refreshSales()
      await navigate(draftsListPath, { state: { notice: `Đã lưu tạm đơn ${order.orderCode}` } })
    },
  })
}
