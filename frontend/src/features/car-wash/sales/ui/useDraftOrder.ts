import { createContext, useContext } from 'react'
import type { DraftOrder, DraftOrderAction } from '../domain/draftOrder'

export interface DraftOrderContextValue {
  /** Trống khi đang đọc đơn từ máy. */
  readonly draft: DraftOrder | null
  readonly dispatch: (action: DraftOrderAction) => void
  /** Bắt đầu đơn mới với mã chống trùng mới; đơn cũ trên máy bị bỏ (đơn đã Lưu tạm vẫn còn trên máy chủ). */
  readonly startNewOrder: () => void
  /** Mở một đơn khác, ví dụ đơn lưu tạm từ M08 hay đơn tạo lại từ M09. */
  readonly replaceDraft: (draft: DraftOrder) => void
  /** Có đơn đang nhập từ lần trước: M03 hỏi Tiếp tục hay Bỏ và tạo đơn mới (mục 3.3). */
  readonly isResumeChoicePending: boolean
  readonly resume: () => void
  /** Không đọc hay ghi được đơn xuống máy (trình duyệt chặn, đầy bộ nhớ): đơn vẫn dùng được nhưng mất khi đóng app (F38). */
  readonly isDeviceSaveFailing: boolean
}

export const DraftOrderContext = createContext<DraftOrderContextValue | null>(null)

/** Chỉ dùng bên trong DraftOrderProvider (app lắp quanh mọi trang sau khi đăng nhập). */
export function useDraftOrder(): DraftOrderContextValue {
  const context = useContext(DraftOrderContext)
  if (context === null) {
    throw new Error('useDraftOrder chỉ dùng bên trong DraftOrderProvider')
  }
  return context
}
