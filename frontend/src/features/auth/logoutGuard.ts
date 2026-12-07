import { createContext, useContext } from 'react'

/**
 * Việc cần làm quanh đăng xuất mà phần đăng nhập không tự biết (N28): đơn đang nhập, dữ liệu bán hàng trên máy. Mảng
 * bán hàng cung cấp; phần chung không import car-wash.
 */
export interface LogoutGuard {
  /** Còn đơn đang nhập có hàng: hỏi Lưu tạm / Bỏ đơn / Ở lại. */
  readonly hasUnfinishedOrder: boolean
  /** Lưu tạm cần máy chủ: mất mạng thì không có nút này. */
  readonly canSaveUnfinishedOrder: boolean
  readonly saveUnfinishedOrder: () => Promise<void>
  /** Đơn của người này còn chờ đồng bộ trên máy: còn thì không đăng xuất được (mục 4.10, quy tắc 7). */
  readonly waitingSyncCount: number
  /** Đăng xuất xong thì xoá dữ liệu bán hàng trên máy (mục 3.3, 16.2). */
  readonly clearDeviceData: () => Promise<void>
}

export const LogoutGuardContext = createContext<LogoutGuard | null>(null)

/** Trống khi chưa có mảng nào cần hỏi, ví dụ màn kiểm tra phiên. */
export function useLogoutGuard(): LogoutGuard | null {
  return useContext(LogoutGuardContext)
}
