import { ApiError, ClientErrorCode, type FieldErrors } from './ApiError'
import { notifySessionExpired } from './sessionExpiry'

// Luôn gọi đường dẫn tương đối: cùng một bản build chạy ở máy tiệm, LAN_IP hay VPS (docs/code-conventions.md, "Ngoại tuyến")
const apiPrefix = '/api/'

// Máy chủ trả 401 khi chưa đăng nhập hoặc phiên đã hết; đăng nhập sai trả 400, 403 (docs/design/glossary.md)
const unauthorizedStatus = 401

// Wi-Fi còn mà máy chủ treo thì fetch chờ hàng phút: quá 15 giây coi như mất mạng, để lần ghi đi tiếp sang hỏi lại hoặc
// chờ đồng bộ (mục 4.10 quy tắc 1). Không áp dụng cho gửi ảnh, vì mạng chậm có thể cần lâu hơn
const writeTimeoutMs = 15_000

type Method = 'GET' | 'POST' | 'PUT' | 'DELETE'

/**
 * Gọi API của app. Lỗi khi gọi thành ApiError, kể cả mất mạng và trả lời không phải JSON.
 * Hai trường hợp không phải ApiError: đường dẫn sai (lỗi lập trình, ném Error) và yêu cầu bị huỷ bằng signal (ném lại nguyên lỗi huỷ).
 * Kiểu trả về do người gọi khai báo theo hợp đồng API; máy chủ là nơi kiểm tra dữ liệu.
 */
export const httpClient = {
  get<TResponse>(path: string, signal?: AbortSignal): Promise<TResponse> {
    return send<TResponse>('GET', path, undefined, signal)
  },
  /** @param signal Chỉ cho lần gửi không ghi gì, ví dụ xem trước quyết toán (PM11). */
  post<TResponse>(path: string, body: unknown, signal?: AbortSignal): Promise<TResponse> {
    return send<TResponse>('POST', path, body, signal)
  },
  put<TResponse>(path: string, body: unknown): Promise<TResponse> {
    return send<TResponse>('PUT', path, body)
  },
  /** Gửi chính nội dung file, ví dụ ảnh CCCD (PM06). */
  async putFile(path: string, file: Blob): Promise<void> {
    await send<undefined>('PUT', path, file)
  },
  /**
   * Gửi nội dung JSON rồi tới file lớn, trong một yêu cầu (M26). JSON đứng trước để máy chủ kiểm tra mật khẩu trước khi nhận
   * file. Không đặt giờ chờ vì file có thể lớn.
   */
  postWithFile<TResponse>(path: string, body: unknown, file: File): Promise<TResponse> {
    const form = new FormData()
    form.append('request', new Blob([JSON.stringify(body)], { type: 'application/json' }))
    form.append('file', file)
    return send<TResponse>('POST', path, form)
  },
  delete<TResponse>(path: string): Promise<TResponse> {
    return send<TResponse>('DELETE', path)
  },
  /** Tải file (Excel của M19). Tên file lấy từ Content-Disposition máy chủ gửi. */
  getFile(path: string): Promise<DownloadedFile> {
    return receiveFile(path, { method: 'GET' })
  },
  /** Tải file mà yêu cầu có nội dung riêng tư, ví dụ bản sao lưu (M26). Không đặt giờ chờ vì file có thể lớn. */
  postForFile(path: string, body: unknown): Promise<DownloadedFile> {
    return receiveFile(path, {
      method: 'POST',
      headers: buildHeaders(body),
      body: JSON.stringify(body),
    })
  },
}

export interface DownloadedFile {
  readonly blob: Blob
  readonly fileName: string
}

// ASP.NET ghi: attachment; filename=BaoCaoQuy_2026-12-01_2026-12-01.xlsx; filename*=UTF-8''...
const fileNamePattern = /filename=([^;]+)/

async function receiveFile(path: string, init: RequestInit): Promise<DownloadedFile> {
  assertApiPath(path)
  const response = await fetchOrThrowNetworkError(path, init)
  if (response.status === unauthorizedStatus) {
    notifySessionExpired()
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  const fileName = fileNamePattern.exec(response.headers.get('Content-Disposition') ?? '')?.[1]
  return { blob: await readBlob(response), fileName: fileName?.replaceAll('"', '') ?? 'bao-cao' }
}

// Đứt giữa lúc nhận (mất mạng, máy chủ lỗi giữa chừng): không lưu file thiếu
async function readBlob(response: Response): Promise<Blob> {
  try {
    return await response.blob()
  } catch {
    throw new ApiError(null, ClientErrorCode.networkUnavailable)
  }
}

function assertApiPath(path: string): void {
  if (!isApiPath(path)) {
    throw new Error(`Đường dẫn API phải bắt đầu bằng ${apiPrefix}: ${path}`)
  }
}

async function send<TResponse>(
  method: Method,
  path: string,
  body?: unknown,
  signal?: AbortSignal,
): Promise<TResponse> {
  assertApiPath(path)
  const response = await fetchOrThrowNetworkError(
    path,
    {
      method,
      headers: buildHeaders(body),
      body: body === undefined || isFileBody(body) ? body : JSON.stringify(body),
      signal:
        signal ??
        (method === 'GET' || isFileBody(body) ? undefined : AbortSignal.timeout(writeTimeoutMs)),
    },
    signal,
  )

  if (response.status === unauthorizedStatus) {
    notifySessionExpired()
  }

  if (!response.ok) {
    throw await toApiError(response)
  }

  return readJson<TResponse>(response)
}

// Trình duyệt chuẩn hoá ".." và "%2e%2e" trước khi gửi: so cả đường dẫn sau khi chuẩn hoá,
// để một giá trị ghép vào đường dẫn không đưa yêu cầu sang chỗ khác ngoài /api/
function isApiPath(path: string): boolean {
  return (
    path.startsWith(apiPrefix) &&
    new URL(path, window.location.origin).pathname.startsWith(apiPrefix)
  )
}

function isFileBody(body: unknown): body is Blob | FormData {
  return body instanceof Blob || body instanceof FormData
}

function buildHeaders(body: unknown): HeadersInit {
  const headers: Record<string, string> = { Accept: 'application/json' }
  // FormData: trình duyệt tự ghi Content-Type kèm chuỗi ngăn cách các phần
  if (body !== undefined && !(body instanceof FormData)) {
    headers['Content-Type'] = body instanceof Blob ? body.type : 'application/json'
  }
  return headers
}

async function fetchOrThrowNetworkError(
  path: string,
  init: RequestInit,
  callerSignal?: AbortSignal,
): Promise<Response> {
  try {
    return await fetch(path, init)
  } catch (error) {
    // Người gọi đã huỷ (rời màn): để lỗi huỷ đi tiếp, không báo mất mạng. Hết giờ chờ của app thì là mất mạng.
    // Xét theo signal vì abort(lý do) và AbortSignal.timeout() không ném lỗi tên AbortError
    if (callerSignal?.aborted) {
      throw error
    }
    throw new ApiError(null, ClientErrorCode.networkUnavailable)
  }
}

async function readJson<TResponse>(response: Response): Promise<TResponse> {
  // 204 không có nội dung
  if (response.status === 204) {
    return undefined as TResponse
  }

  try {
    return (await response.json()) as TResponse
  } catch (error) {
    // Đứt mạng hoặc hết giờ giữa lúc nhận: máy chủ có thể đã ghi, khác với trả lời sai dạng
    if (!(error instanceof SyntaxError)) {
      throw new ApiError(null, ClientErrorCode.networkUnavailable)
    }
    throw new ApiError(response.status, ClientErrorCode.invalidResponse)
  }
}

/** Đọc ProblemDetails có `code`; trang lỗi không phải JSON thì báo INVALID_RESPONSE. */
async function toApiError(response: Response): Promise<ApiError> {
  let problem: unknown
  try {
    problem = await response.json()
  } catch {
    return new ApiError(response.status, ClientErrorCode.invalidResponse)
  }

  if (!isRecord(problem) || typeof problem.code !== 'string') {
    return new ApiError(response.status, ClientErrorCode.invalidResponse)
  }

  return new ApiError(response.status, problem.code, readFieldErrors(problem.errors), problem)
}

function readFieldErrors(errors: unknown): FieldErrors {
  if (!isRecord(errors)) {
    return {}
  }

  const fieldErrors: Record<string, readonly string[]> = {}
  for (const [field, messages] of Object.entries(errors)) {
    if (Array.isArray(messages)) {
      fieldErrors[field] = messages.filter(
        (message): message is string => typeof message === 'string',
      )
    }
  }
  return fieldErrors
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}
