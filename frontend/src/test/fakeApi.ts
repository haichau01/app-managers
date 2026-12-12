import { vi } from 'vitest'

export function jsonResponse(status: number, body: unknown): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

/** ProblemDetails có `code` như máy chủ trả (mục 6 thiết kế source base). */
export function problemResponse(status: number, code: string): Response {
  return jsonResponse(status, { status, code })
}

export function noContentResponse(): Response {
  return new Response(null, { status: 204 })
}

type Handler = () => Response | Promise<Response>

/**
 * Thay fetch bằng máy chủ giả theo "PHƯƠNG_THỨC /đường-dẫn". Gọi đường dẫn chưa khai thì trả lỗi 500
 * (ném lỗi thì httpClient đổi thành mất mạng, dễ hiểu nhầm). Gỡ bằng vi.unstubAllGlobals().
 */
export function fakeApi(handlers: Readonly<Record<string, Handler>>) {
  const fetchMock = vi.fn<typeof fetch>((input, init) => {
    const method = init?.method ?? 'GET'
    const key = `${method} ${requestUrl(input)}`
    const handler = handlers[key]
    if (!handler) {
      return Promise.resolve(problemResponse(500, `UNDECLARED_IN_TEST: ${key}`))
    }
    return Promise.resolve(handler())
  })
  vi.stubGlobal('fetch', (input: RequestInfo | URL, init?: RequestInit) => {
    // App đã đăng nhập tự hỏi giờ máy chủ để bán khi mất mạng (OfflineSyncRunner). Test không khai thì trả lời sẵn và
    // không tính vào fetchMock, để "không gọi API" vẫn nói về màn đang test
    if (requestUrl(input) === syncInfoPath && !(`GET ${syncInfoPath}` in handlers)) {
      return Promise.resolve(
        jsonResponse(200, { deviceCode: testDeviceCode, serverTime: new Date().toISOString() }),
      )
    }
    // Khung của chủ tiệm hỏi có vào phòng trọ không để hiện nút chuyển; không khai thì là không vào được
    if (requestUrl(input) === rentalAccessPath && !(`GET ${rentalAccessPath}` in handlers)) {
      return Promise.resolve(jsonResponse(200, { isSuperAdmin: false, properties: [] }))
    }
    return fetchMock(input, init)
  })
  return fetchMock
}

export const rentalAccessPath = '/api/rental/access'
export const syncInfoPath = '/api/car-wash/sales/sync-info'
export const testDeviceCode = 'TB000001'

/** Thân JSON của lần gọi đầu tiên tới API này. */
export function sentBody(fetchMock: ReturnType<typeof fakeApi>, method: string, path: string) {
  const call = fetchMock.mock.calls.find(
    ([input, init]) => requestUrl(input) === path && (init?.method ?? 'GET') === method,
  )
  const body = call?.[1]?.body
  return typeof body === 'string' ? (JSON.parse(body) as unknown) : undefined
}

// httpClient luôn gọi fetch bằng chuỗi đường dẫn; hai kiểu còn lại để đủ kiểu của fetch
function requestUrl(input: RequestInfo | URL): string {
  if (typeof input === 'string') {
    return input
  }
  return input instanceof URL ? input.href : input.url
}
