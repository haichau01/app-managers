import type { DraftOrder } from '../domain/draftOrder'

/** "Đơn DH000012" khi đã lưu tạm, "Đơn mới" khi chưa. */
export function orderTitleOf(draft: DraftOrder): string {
  return draft.saved ? `Đơn ${draft.saved.orderCode}` : 'Đơn mới'
}
