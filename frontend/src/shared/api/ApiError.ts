/** Mã lỗi phía React, khi lỗi không đến từ app (.claude/glossary.md, "Mã lỗi API chung"). */
export const ClientErrorCode = {
  networkUnavailable: 'NETWORK_UNAVAILABLE',
  invalidResponse: 'INVALID_RESPONSE',
} as const

/** Mã lỗi chung của máy chủ mà phần chung của React cần nhận ra (.claude/glossary.md, "Mã lỗi API chung"). */
export const CommonErrorCode = {
  unauthenticated: 'UNAUTHENTICATED',
  forbidden: 'FORBIDDEN',
} as const

export type FieldErrors = Readonly<Record<string, readonly string[]>>

/** Mọi trường của ProblemDetails, gồm dữ liệu kèm lỗi nghiệp vụ, ví dụ `productCount` của CATEGORY_HAS_PRODUCTS. */
export type ProblemFields = Readonly<Record<string, unknown>>

/**
 * Lỗi khi gọi API, có `code` ổn định để tra câu tiếng Việt ở errorMessages.ts (mục 4 thiết kế source base).
 * `status` là null khi yêu cầu không tới được máy chủ.
 */
export class ApiError extends Error {
  readonly status: number | null
  readonly code: string
  readonly fieldErrors: FieldErrors
  readonly problem: ProblemFields

  constructor(
    status: number | null,
    code: string,
    fieldErrors: FieldErrors = {},
    problem: ProblemFields = {},
  ) {
    super(`Gọi API lỗi: ${code}`)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fieldErrors = fieldErrors
    this.problem = problem
  }

  /**
   * Không tới được Caddy hay máy chủ (mất mạng, máy tắt): màn hiện trạng thái mất mạng (mục 7.0).
   * App tắt mà Caddy còn chạy thì Caddy trả trang lỗi 502, thành INVALID_RESPONSE.
   */
  get isNetworkUnavailable(): boolean {
    return this.code === ClientErrorCode.networkUnavailable
  }

  /** Chưa đăng nhập hoặc phiên đã hết (401). */
  get isUnauthenticated(): boolean {
    return this.code === CommonErrorCode.unauthenticated
  }

  /**
   * Đã đăng nhập nhưng vai trò không được làm việc này (bảng 2.2): màn hiện trạng thái không có quyền.
   * So theo mã, không theo 403: khoá tạm khi đăng nhập cũng là 403 nhưng có mã riêng.
   */
  get isForbidden(): boolean {
    return this.code === CommonErrorCode.forbidden
  }
}
