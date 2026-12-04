import { ApiError, ClientErrorCode, type FieldErrors } from './ApiError'

// Luôn gọi đường dẫn tương đối: cùng một bản build chạy ở máy tiệm, LAN_IP hay VPS (CLAUDE.md, Ngoại tuyến)
const apiPrefix = '/api/'

type Method = 'GET' | 'POST'

/**
 * Gọi API của app. Mọi lỗi đều thành ApiError, kể cả mất mạng và trả lời không phải JSON.
 * Kiểu trả về do người gọi khai báo theo hợp đồng API; máy chủ là nơi kiểm tra dữ liệu.
 */
export const httpClient = {
  get<TResponse>(path: string, signal?: AbortSignal): Promise<TResponse> {
    return send<TResponse>('GET', path, undefined, signal)
  },
  post<TResponse>(path: string, body: unknown): Promise<TResponse> {
    return send<TResponse>('POST', path, body)
  },
}

async function send<TResponse>(
  method: Method,
  path: string,
  body?: unknown,
  signal?: AbortSignal,
): Promise<TResponse> {
  if (!path.startsWith(apiPrefix)) {
    throw new Error(`Đường dẫn API phải bắt đầu bằng ${apiPrefix}: ${path}`)
  }

  const response = await fetchOrThrowNetworkError(path, {
    method,
    headers: buildHeaders(body),
    body: body === undefined ? undefined : JSON.stringify(body),
    signal,
  })

  if (!response.ok) {
    throw await toApiError(response)
  }

  return readJson<TResponse>(response)
}

function buildHeaders(body: unknown): HeadersInit {
  const headers: Record<string, string> = { Accept: 'application/json' }
  if (body !== undefined) {
    headers['Content-Type'] = 'application/json'
  }
  return headers
}

async function fetchOrThrowNetworkError(path: string, init: RequestInit): Promise<Response> {
  try {
    return await fetch(path, init)
  } catch (error) {
    // Người dùng rời màn thì để lỗi huỷ đi tiếp, không báo mất mạng
    if (error instanceof DOMException && error.name === 'AbortError') {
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
  } catch {
    throw new ApiError(response.status, ClientErrorCode.invalidResponse)
  }
}

/** Đọc ProblemDetails có `code` (mục 6 thiết kế source base); trang lỗi không phải JSON thì báo INVALID_RESPONSE. */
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

  return new ApiError(response.status, problem.code, readFieldErrors(problem.errors))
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
