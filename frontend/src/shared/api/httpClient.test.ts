import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from './ApiError'
import { errorMessageOf, serverErrorMessage } from './errorMessages'
import { httpClient } from './httpClient'
import { onSessionExpired } from './sessionExpiry'

function respondWith(response: Response) {
  const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(response)
  vi.stubGlobal('fetch', fetchMock)
  return fetchMock
}

function jsonResponse(status: number, body: unknown) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'Content-Type': 'application/json' },
  })
}

async function catchApiError(promise: Promise<unknown>): Promise<ApiError> {
  const error: unknown = await promise.catch((caught: unknown) => caught)
  if (!(error instanceof ApiError)) {
    throw new Error('Mong đợi ApiError')
  }
  return error
}

afterEach(() => {
  vi.unstubAllGlobals()
})

describe('httpClient', () => {
  it('gọi đường dẫn tương đối và trả JSON', async () => {
    const fetchMock = respondWith(jsonResponse(200, { status: 'ok' }))

    const result = await httpClient.get<{ status: string }>('/api/health')

    expect(result).toEqual({ status: 'ok' })
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/health',
      expect.objectContaining({ method: 'GET' }),
    )
  })

  it('gửi thân JSON khi POST', async () => {
    const fetchMock = respondWith(new Response(null, { status: 204 }))

    await httpClient.post('/api/auth/login', { username: 'chutiem' })

    const init = fetchMock.mock.calls[0]?.[1]
    expect(init?.body).toBe('{"username":"chutiem"}')
    expect(init?.headers).toMatchObject({ 'Content-Type': 'application/json' })
  })

  it('máy chủ im lặng khi ghi: hết giờ chờ thì báo mất mạng', async () => {
    const timeout = new AbortController()
    vi.spyOn(AbortSignal, 'timeout').mockReturnValue(timeout.signal)
    vi.stubGlobal(
      'fetch',
      (_path: string, init: RequestInit) =>
        new Promise((_resolve, reject) => {
          init.signal?.addEventListener('abort', () => {
            reject(new DOMException('Hết giờ', 'TimeoutError'))
          })
        }),
    )

    const failed = catchApiError(httpClient.post('/api/car-wash/orders/checkout', {}))
    timeout.abort()

    expect((await failed).code).toBe('NETWORK_UNAVAILABLE')
    vi.restoreAllMocks()
  })

  it('từ chối đường dẫn không bắt đầu bằng /api/', async () => {
    respondWith(jsonResponse(200, {}))

    await expect(httpClient.get('https://192.168.1.10/api/health')).rejects.toThrow('/api/')
  })

  it('đọc mã lỗi và lỗi theo trường từ ProblemDetails', async () => {
    respondWith(
      jsonResponse(400, {
        status: 400,
        code: 'VALIDATION_FAILED',
        errors: { name: ['Tên không được trống'] },
      }),
    )

    const error = await catchApiError(httpClient.post('/api/car-wash/categories', {}))

    expect(error.status).toBe(400)
    expect(error.code).toBe('VALIDATION_FAILED')
    expect(error.fieldErrors).toEqual({ name: ['Tên không được trống'] })
  })

  // Lỗi nghiệp vụ có thể kèm số liệu để ghép câu, ví dụ "Danh mục còn 5 hàng hoá" (M10)
  it('giữ dữ liệu kèm lỗi nghiệp vụ', async () => {
    respondWith(jsonResponse(409, { status: 409, code: 'CATEGORY_HAS_PRODUCTS', productCount: 5 }))

    const error = await catchApiError(httpClient.delete('/api/car-wash/categories/3'))

    expect(error.code).toBe('CATEGORY_HAS_PRODUCTS')
    expect(error.problem.productCount).toBe(5)
  })

  it('gửi DELETE không có thân', async () => {
    const fetchMock = respondWith(new Response(null, { status: 204 }))

    await httpClient.delete('/api/car-wash/categories/3')

    const init = fetchMock.mock.calls[0]?.[1]
    expect(init?.method).toBe('DELETE')
    expect(init?.body).toBeUndefined()
  })

  it('báo mất mạng khi không gửi được yêu cầu', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed to fetch')),
    )

    const error = await catchApiError(httpClient.get('/api/health'))

    expect(error.status).toBeNull()
    expect(error.isNetworkUnavailable).toBe(true)
  })

  it('báo trả lời sai dạng khi trang lỗi không phải JSON', async () => {
    respondWith(new Response('<html>502 Bad Gateway</html>', { status: 502 }))

    const error = await catchApiError(httpClient.get('/api/health'))

    expect(error.status).toBe(502)
    expect(error.code).toBe('INVALID_RESPONSE')
  })

  it('để lỗi huỷ đi tiếp khi người gọi huỷ, kể cả huỷ có lý do riêng', async () => {
    const controller = new AbortController()
    controller.abort('rời màn')
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue('rời màn'))

    await expect(httpClient.get('/api/health', controller.signal)).rejects.toBe('rời màn')
  })

  it.each(['/api/../admin', '/api/%2e%2e/admin'])(
    'từ chối đường dẫn ra khỏi /api/ sau khi chuẩn hoá: %s',
    async (path) => {
      respondWith(jsonResponse(200, {}))

      await expect(httpClient.get(path)).rejects.toThrow('/api/')
    },
  )

  it('401 thì báo phiên đã hết cho app rồi vẫn ném lỗi', async () => {
    respondWith(jsonResponse(401, { code: 'UNAUTHENTICATED' }))
    const listener = vi.fn<() => void>()
    const stopListening = onSessionExpired(listener)

    const error = await catchApiError(httpClient.get('/api/auth/me'))
    stopListening()

    expect(listener).toHaveBeenCalledOnce()
    expect(error.isUnauthenticated).toBe(true)
  })

  it('403 không báo phiên đã hết', async () => {
    respondWith(jsonResponse(403, { code: 'FORBIDDEN' }))
    const listener = vi.fn<() => void>()
    const stopListening = onSessionExpired(listener)

    await catchApiError(httpClient.get('/api/settings'))
    stopListening()

    expect(listener).not.toHaveBeenCalled()
  })
})

describe('errorMessageOf', () => {
  it('trả câu tiếng Việt theo mã lỗi', () => {
    expect(errorMessageOf(new ApiError(null, 'NETWORK_UNAVAILABLE'))).toBe(
      'Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.',
    )
  })

  it('trả câu chung khi mã chưa có câu riêng hoặc lỗi không phải ApiError', () => {
    expect(errorMessageOf(new ApiError(500, 'INTERNAL_ERROR'))).toBe(serverErrorMessage)
    expect(errorMessageOf(new Error('lỗi lập trình'))).toBe(serverErrorMessage)
  })
})
