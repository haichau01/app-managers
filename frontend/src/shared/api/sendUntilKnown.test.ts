import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from './ApiError'
import { ResultUnknownError, sendUntilKnown } from './sendUntilKnown'

afterEach(() => {
  vi.useRealTimers()
})

describe('sendUntilKnown', () => {
  it('mất mạng rồi có mạng thì gửi lại và trả kết quả', async () => {
    vi.useFakeTimers()
    const send = vi
      .fn<() => Promise<string>>()
      .mockRejectedValueOnce(new ApiError(null, 'NETWORK_UNAVAILABLE'))
      .mockResolvedValueOnce('PT000001')
    const onChecking = vi.fn()

    const result = sendUntilKnown(send, onChecking)
    await vi.advanceTimersByTimeAsync(3_000)

    await expect(result).resolves.toBe('PT000001')
    expect(send).toHaveBeenCalledTimes(2)
    expect(onChecking).toHaveBeenCalledOnce()
  })

  it('lỗi nghiệp vụ thì báo ngay, không gửi lại', async () => {
    const send = vi.fn(() => Promise.reject(new ApiError(409, 'FUND_INACTIVE')))

    await expect(sendUntilKnown(send, vi.fn())).rejects.toMatchObject({ code: 'FUND_INACTIVE' })
    expect(send).toHaveBeenCalledOnce()
  })

  it('hỏi lại 15 giây vẫn lỗi máy chủ thì báo chưa rõ kết quả', async () => {
    vi.useFakeTimers()
    const send = vi.fn(() => Promise.reject(new ApiError(502, 'INVALID_RESPONSE')))

    const result = sendUntilKnown(send, vi.fn())
    const assertion = expect(result).rejects.toBeInstanceOf(ResultUnknownError)
    await vi.advanceTimersByTimeAsync(15_000)

    await assertion
  })
})
