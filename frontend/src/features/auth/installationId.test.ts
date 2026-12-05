import { beforeEach, describe, expect, it } from 'vitest'
import { getInstallationId } from './installationId'

beforeEach(() => {
  localStorage.clear()
})

describe('getInstallationId', () => {
  it('lần đầu tạo UUID, lần sau dùng lại để máy không thành thiết bị mới', () => {
    const first = getInstallationId()

    expect(first).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/)
    expect(getInstallationId()).toBe(first)
  })

  it('giá trị lưu bị hỏng thì tạo mã mới', () => {
    localStorage.setItem('app-managers.installation-id', 'khong-phai-uuid')

    expect(getInstallationId()).not.toBe('khong-phai-uuid')
  })
})
