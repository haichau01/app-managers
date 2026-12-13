import { useIsMutating } from '@tanstack/react-query'
import { useState } from 'react'
import { ResultUnknownError } from '../../shared/api/sendUntilKnown'

export const receiptMutationKey = ['rental-receipt'] as const

// Lần thu chưa rõ máy chủ đã ghi chưa: đóng bảng rồi mở lại vẫn phải gửi đúng mã cũ, nếu không sẽ ghi hai phiếu (PNT10)
const unclearKeys = new Map<string, string>()

/**
 * Mã chống trùng của một lần thu.
 * @param scope Hợp đồng kèm số tiền còn phải thu đang thấy. Lần trước thật ra đã ghi thì số này giảm sau khi tải lại, nên
 * lần thu kế tiếp có mã mới; chưa ghi thì số còn nguyên và mã cũ được dùng lại.
 */
export function useReceiptKey(scope: string): {
  idempotencyKey: string
  settle: (error: Error | null) => void
} {
  const [receipt] = useState(() => ({
    scope,
    idempotencyKey: unclearKeys.get(scope) ?? crypto.randomUUID(),
  }))
  return {
    idempotencyKey: receipt.idempotencyKey,
    settle: (error) => {
      if (error instanceof ResultUnknownError) {
        unclearKeys.set(receipt.scope, receipt.idempotencyKey)
      } else {
        unclearKeys.delete(receipt.scope)
      }
    },
  }
}

/** Đang gửi thì chưa cho đóng bảng thu tiền, nhận cọc. */
export function useIsSavingReceipt(): boolean {
  return useIsMutating({ mutationKey: receiptMutationKey }) > 0
}
