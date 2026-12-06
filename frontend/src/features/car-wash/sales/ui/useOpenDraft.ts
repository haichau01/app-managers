import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { draftFromOrder } from '../domain/draftOrder'
import { salesApi } from '../salesApi'
import { cartPath } from '../salesPaths'
import { useDraftOrder } from './useDraftOrder'

/**
 * Mở đơn lưu tạm vào giỏ hàng M04 (M08 → M04, M09). Máy đang có đơn khác còn hàng thì hỏi trước, vì đơn trên máy sẽ được
 * thay (mục 3.3: mỗi máy một đơn đang nhập).
 */
export function useOpenDraft() {
  const { draft, replaceDraft } = useDraftOrder()
  const navigate = useNavigate()
  const [orderIdToConfirm, setOrderIdToConfirm] = useState<number | null>(null)
  const open = useMutation({
    mutationFn: (orderId: number) => salesApi.get(orderId),
    onSuccess: async (order) => {
      if (draft === null) {
        return
      }
      replaceDraft(draftFromOrder(draft.userId, order))
      setOrderIdToConfirm(null)
      await navigate(cartPath)
    },
  })

  function replacesOtherOrder(orderId: number): boolean {
    return draft !== null && draft.lines.length > 0 && draft.saved?.orderId !== orderId
  }

  return {
    error: open.error,
    isPending: open.isPending,
    orderIdToConfirm,
    request: (orderId: number) => {
      // Đơn này đang mở trên máy: giữ bản trên máy, có thể có sửa đổi chưa lưu
      if (draft?.saved?.orderId === orderId) {
        void navigate(cartPath)
        return
      }
      if (replacesOtherOrder(orderId)) {
        setOrderIdToConfirm(orderId)
        return
      }
      open.mutate(orderId)
    },
    confirm: () => {
      if (orderIdToConfirm !== null) {
        open.mutate(orderIdToConfirm)
      }
    },
    cancel: () => {
      setOrderIdToConfirm(null)
    },
  }
}
