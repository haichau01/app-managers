import { ApiError } from './ApiError'

// M06, M14, M22: hỏi lại máy chủ trong 15 giây trước khi báo chưa rõ kết quả
const checkingWindowMs = 15_000
const retryDelayMs = 3_000

/** Không tới được máy chủ, hoặc máy chủ, Caddy lỗi giữa chừng: có thể máy chủ đã ghi (4.3). */
export function isResultUncertain(error: unknown): boolean {
  if (!(error instanceof ApiError)) {
    return false
  }
  return error.status === null || error.status >= 500
}

/** Hỏi lại 15 giây vẫn chưa rõ máy chủ đã ghi chưa. */
export class ResultUnknownError extends Error {
  constructor() {
    super('Chưa rõ máy chủ đã ghi chưa')
    this.name = 'ResultUnknownError'
  }
}

/**
 * Gửi yêu cầu có mã chống trùng; chưa rõ kết quả thì tự gửi lại đúng yêu cầu đó mỗi 3 giây, trong 15 giây. Gửi lại an
 * toàn vì cùng mã thì máy chủ trả bản đã ghi, không ghi lần hai (NT19).
 */
export async function sendUntilKnown<T>(
  send: () => Promise<T>,
  onChecking: () => void,
): Promise<T> {
  const startedAt = Date.now()
  for (;;) {
    try {
      return await send()
    } catch (error) {
      if (!isResultUncertain(error)) {
        throw error
      }
      if (Date.now() - startedAt >= checkingWindowMs) {
        throw new ResultUnknownError()
      }
      onChecking()
      await new Promise((resolve) => setTimeout(resolve, retryDelayMs))
    }
  }
}
