import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { reloadPageAt } from '../../shared/reloadPageAt'
import { fakeApi, noContentResponse, problemResponse } from '../../test/fakeApi'
import { LogoutButton } from './LogoutButton'
import { LogoutGuardContext, type LogoutGuard } from './logoutGuard'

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

function fakeGuard(overrides: Partial<LogoutGuard> = {}): LogoutGuard {
  return {
    hasUnfinishedOrder: true,
    canSaveUnfinishedOrder: true,
    saveUnfinishedOrder: vi.fn(() => Promise.resolve()),
    waitingSyncCount: 0,
    clearDeviceData: vi.fn(() => Promise.resolve()),
    ...overrides,
  }
}

function renderWithGuard(guard: LogoutGuard) {
  render(
    <LogoutGuardContext value={guard}>
      <LogoutButton className="button" />
    </LogoutGuardContext>,
  )
}

// N28: còn đơn đang nhập thì hỏi; đăng xuất xong xoá dữ liệu bán hàng trên máy
describe('đăng xuất khi còn đơn đang nhập', () => {
  it('Bỏ đơn: đăng xuất, xoá dữ liệu trên máy rồi nạp lại trang', async () => {
    fakeApi({ 'POST /api/auth/logout': () => noContentResponse() })
    const guard = fakeGuard()
    renderWithGuard(guard)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))
    fireEvent.click(screen.getByRole('button', { name: 'Bỏ đơn' }))

    await vi.waitFor(() => {
      expect(reloadPageAt).toHaveBeenCalledWith('/')
    })
    expect(guard.clearDeviceData).toHaveBeenCalledOnce()
    expect(guard.saveUnfinishedOrder).not.toHaveBeenCalled()
  })

  it('Lưu tạm: lưu đơn trước rồi mới đăng xuất', async () => {
    fakeApi({ 'POST /api/auth/logout': () => noContentResponse() })
    const guard = fakeGuard()
    renderWithGuard(guard)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))
    fireEvent.click(screen.getByRole('button', { name: 'Lưu tạm' }))

    await vi.waitFor(() => {
      expect(reloadPageAt).toHaveBeenCalledWith('/')
    })
    expect(guard.saveUnfinishedOrder).toHaveBeenCalledOnce()
  })

  it('mất mạng thì không có Lưu tạm', () => {
    renderWithGuard(fakeGuard({ canSaveUnfinishedOrder: false }))

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))

    expect(screen.queryByRole('button', { name: 'Lưu tạm' })).not.toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Ở lại' })).toBeInTheDocument()
  })
})

// Mục 4.10, quy tắc 7: còn đơn chờ đồng bộ thì không đăng xuất được
describe('đăng xuất khi còn đơn chờ đồng bộ', () => {
  it('báo số đơn chờ và không gọi máy chủ', () => {
    const guard = fakeGuard({ hasUnfinishedOrder: false, waitingSyncCount: 2 })
    renderWithGuard(guard)

    fireEvent.click(screen.getByRole('button', { name: 'Đăng xuất' }))

    expect(screen.getByRole('alert')).toHaveTextContent('Còn 2 đơn chờ đồng bộ')
    expect(guard.clearDeviceData).not.toHaveBeenCalled()
    expect(reloadPageAt).not.toHaveBeenCalled()
  })
})
