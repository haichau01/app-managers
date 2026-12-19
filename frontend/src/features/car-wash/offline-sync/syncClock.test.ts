import { describe, expect, it } from 'vitest'
import { deviceCopies } from '../../../storage/deviceCopies'
import { nextTemporaryCode, stampSale } from './syncClock'

// Mục 4.10, quy tắc 2, 3
describe('giờ bán và mã tạm', () => {
  it('giờ bán là giờ điện thoại cộng độ lệch đo ở lần kết nối trước (NT23)', async () => {
    const threeHours = 3 * 60 * 60 * 1000
    await deviceCopies.save('sync-clock', 1, {
      deviceCode: 'TB000001',
      serverTime: '2026-12-07T03:00:00.000Z',
      offsetMs: threeHours,
    })
    const phoneTime = new Date('2026-12-07T01:00:00.000Z').getTime()

    const stamp = await stampSale(phoneTime)

    expect(stamp).toEqual({
      deviceCode: 'TB000001',
      soldAt: '2026-12-07T04:00:00.000Z',
      lastConnectedAt: '2026-12-07T03:00:00.000Z',
    })
  })

  it('giờ bán không sớm hơn giờ kết nối dù sai số đo', async () => {
    await deviceCopies.save('sync-clock', 1, {
      deviceCode: 'TB000001',
      // Máy chủ trả giờ có 7 chữ số lẻ
      serverTime: '2026-12-07T03:00:00.5001234Z',
      offsetMs: 0,
    })

    const stamp = await stampSale(new Date('2026-12-07T03:00:00.000Z').getTime())

    expect(stamp?.soldAt).toBe('2026-12-07T03:00:00.500Z')
    expect(stamp?.lastConnectedAt).toBe('2026-12-07T03:00:00.500Z')
  })

  it('mã tạm tăng dần theo máy, dạng T-<mã thiết bị>-0001', async () => {
    const first = await nextTemporaryCode('TB000001')
    const second = await nextTemporaryCode('TB000001')

    expect(first).toBe('T-TB000001-0001')
    expect(second).toBe('T-TB000001-0002')
  })
})
