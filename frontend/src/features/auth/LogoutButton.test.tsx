import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { reloadPageAt } from '../../shared/reloadPageAt'
import { fakeApi, noContentResponse, problemResponse } from '../../test/fakeApi'
import { LogoutButton } from './LogoutButton'

vi.mock('../../shared/reloadPageAt', () => ({ reloadPageAt: vi.fn() }))

afterEach(() => {
  vi.unstubAllGlobals()
  vi.mocked(reloadPageAt).mockClear()
})

// F01, mục 3.3
describe('LogoutButton', () => {
  it('đăng xuất xong thì nạp lại trang ở Tổng quan', async () => {
    const fetchMock = fakeApi({ 'POST /api/auth/logout': () => noContentResponse() })
    render(<LogoutButton className="button" />)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))

    await vi.waitFor(() => {
      expect(reloadPageAt).toHaveBeenCalledWith('/')
    })
    expect(fetchMock).toHaveBeenCalledOnce()
  })

  it('đang gửi thì khoá nút', () => {
    fakeApi({ 'POST /api/auth/logout': () => new Promise<Response>(() => undefined) })
    render(<LogoutButton className="button" />)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))

    expect(screen.getByRole('button', { name: 'Đang đăng xuất…' })).toBeDisabled()
  })

  it('lỗi thì báo, ở lại và cho bấm lại', async () => {
    fakeApi({ 'POST /api/auth/logout': () => problemResponse(500, 'INTERNAL_ERROR') })
    render(<LogoutButton className="button" />)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Chưa thực hiện được')
    expect(screen.getByRole('button', { name: 'Đăng xuất' })).toBeEnabled()
    expect(reloadPageAt).not.toHaveBeenCalled()
  })
})
