import { ApiError } from '../../../shared/api/ApiError'
import { ResultUnknownError } from '../../../shared/api/sendUntilKnown'

/**
 * Câu báo khi chưa rõ máy chủ đã ghi `document` (hợp đồng, phiếu nhận cọc) chưa; null với lỗi khác. Bấm lại an toàn vì
 * cùng mã chống trùng.
 */
export function unclearResultMessageOf(error: Error | null, document: string): string | null {
  if (error instanceof ResultUnknownError) {
    return `Chưa rõ ${document} đã lưu chưa. Kiểm tra mạng rồi bấm lại lần nữa, app chỉ ghi một lần.`
  }
  return error instanceof ApiError && error.code === 'IDEMPOTENCY_KEY_REUSED'
    ? `Lần bấm trước đã lưu ${document} với nội dung khác. Mở lại phòng để xem.`
    : null
}
