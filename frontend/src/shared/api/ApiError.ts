/** Mã lỗi phía React, khi lỗi không đến từ app (.claude/glossary.md, "Mã lỗi API chung"). */
export const ClientErrorCode = {
  networkUnavailable: 'NETWORK_UNAVAILABLE',
  invalidResponse: 'INVALID_RESPONSE',
} as const

export type FieldErrors = Readonly<Record<string, readonly string[]>>

/**
 * Lỗi khi gọi API, có `code` ổn định để tra câu tiếng Việt ở errorMessages.ts (mục 4 thiết kế source base).
 * `status` là null khi yêu cầu không tới được máy chủ.
 */
export class ApiError extends Error {
  readonly status: number | null
  readonly code: string
  readonly fieldErrors: FieldErrors

  constructor(status: number | null, code: string, fieldErrors: FieldErrors = {}) {
    super(`Gọi API lỗi: ${code}`)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
  }

  /**
   * Không tới được Caddy hay máy chủ (mất mạng, máy tắt): màn hiện trạng thái mất mạng (mục 7.0).
   * App tắt mà Caddy còn chạy thì Caddy trả trang lỗi 502, thành INVALID_RESPONSE.
   */
  get isNetworkUnavailable(): boolean {
    return this.code === ClientErrorCode.networkUnavailable
  }
}
