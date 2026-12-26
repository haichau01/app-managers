import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import { duplicateOrder } from '../domain/draftOrder'
import { salesApi, type OrderDetail } from '../salesApi'
import { cartPath } from '../salesPaths'
import { useDraftOrder } from './useDraftOrder'

/** Nhân đôi một đơn vào giỏ hàng (M09). Máy đang có đơn khác còn hàng thì hỏi trước, như mở đơn lưu tạm. */
export function useDuplicateOrder(order: OrderDetail) {
  const { draft, replaceDraft } = useDraftOrder()
  const navigate = useNavigate()
  const [isConfirming, setIsConfirming] = useState(false)
  const duplicate = useMutation({
    mutationFn: () => salesApi.catalog(),
    onSuccess: async (catalog) => {
      if (draft === null) {
        return
      }
      setIsConfirming(false)
      replaceDraft(duplicateOrder(draft.userId, crypto.randomUUID(), order, catalog.products))
      await navigate(cartPath)
    },
  })

  return {
    error: duplicate.error,
    isPending: duplicate.isPending,
    isConfirming,
    request: () => {
      if (draft !== null && draft.lines.length > 0) {
        setIsConfirming(true)
      } else {
        duplicate.mutate()
      }
    },
    confirm: () => {
      duplicate.mutate()
    },
    cancel: () => {
      setIsConfirming(false)
    },
  }
}
