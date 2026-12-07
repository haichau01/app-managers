import { act, fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import type { CurrentUser } from '../features/auth/authApi'
import { notifySessionExpired } from '../shared/api/sessionExpiry'
import { fakeApi, jsonResponse, noContentResponse, problemResponse } from '../test/fakeApi'
import { signedInUserCopy } from '../features/auth/signedInUserCopy'
import { App } from './App'

const owner: CurrentUser = {
  userId: 1,
  firstName: 'Lan',
  fullName: 'Nguyễn Thị Lan',
  role: 'OWNER',
}
const cashier: CurrentUser = {
  userId: 2,
  firstName: 'Na',
  fullName: 'Trần Thị Na',
  role: 'CASHIER',
}

const notSignedIn = () => problemResponse(401, 'UNAUTHENTICATED')

beforeEach(async () => {
  window.history.replaceState(null, '', '/')
  localStorage.clear()
  await signedInUserCopy.remove()
})

afterEach(() => {
  vi.unstubAllGlobals()
})

async function findLoginPage() {
  return screen.findByRole('button', { name: 'Đăng nhập' })
}

describe('App', () => {
  it('chưa đăng nhập thì hiện màn đăng nhập', async () => {
    fakeApi({ 'GET /api/auth/me': notSignedIn })

    render(<App />)

    expect(await findLoginPage()).toBeInTheDocument()
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  // M01 hiện tên tiệm; lấy tên lỗi thì vẫn đăng nhập được với tên app
  it('màn đăng nhập hiện tên tiệm', async () => {
    fakeApi({
      'GET /api/auth/me': notSignedIn,
      'GET /api/settings/shop-name': () => jsonResponse(200, { name: 'Rửa xe Hải Châu' }),
    })

    render(<App />)

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Rửa xe Hải Châu' }),
    ).toBeInTheDocument()
  })

  it('không lấy được tên tiệm thì hiện tên app', async () => {
    fakeApi({
      'GET /api/auth/me': notSignedIn,
      'GET /api/settings/shop-name': () => problemResponse(500, 'INTERNAL_ERROR'),
    })

    render(<App />)

    expect(await findLoginPage()).toBeInTheDocument()
    expect(screen.getByRole('heading', { level: 1, name: 'Quản lý rửa xe' })).toBeInTheDocument()
  })

  it('phiên còn thì vào app với menu theo vai trò trong phiên', async () => {
    fakeApi({ 'GET /api/auth/me': () => jsonResponse(200, cashier) })

    render(<App />)

    const bottomMenu = await screen.findByRole('navigation', { name: 'Menu dưới' })
    expect(bottomMenu).toHaveTextContent('Tài khoản tôi')
    expect(bottomMenu).not.toHaveTextContent('Sổ quỹ')
  })

  it('đăng nhập xong vào Tổng quan (M01 → M02)', async () => {
    window.history.replaceState(null, '', '/settings')
    fakeApi({
      'GET /api/auth/me': notSignedIn,
      'POST /api/auth/login': () => jsonResponse(200, owner),
    })
    render(<App />)
    await findLoginPage()

    fireEvent.change(screen.getByLabelText(/Tên đăng nhập/), { target: { value: 'lan' } })
    fireEvent.change(screen.getByLabelText(/^Mật khẩu/), { target: { value: 'mat-khau' } })
    fireEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))

    expect(await screen.findByRole('heading', { name: 'Tổng quan' })).toBeInTheDocument()
    expect(window.location.pathname).toBe('/')
    expect(screen.getByRole('navigation', { name: 'Menu dưới' })).toHaveTextContent('Sổ quỹ')
  })

  it('phiên hết giữa chừng thì về đăng nhập và báo lý do (mục 3.3)', async () => {
    fakeApi({ 'GET /api/auth/me': () => jsonResponse(200, owner) })
    render(<App />)
    await screen.findByRole('heading', { name: 'Tổng quan' })

    act(() => {
      notifySessionExpired()
    })

    expect(await findLoginPage()).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('Phiên đăng nhập đã hết')
  })

  it('đổi mật khẩu xong thì về đăng nhập và nhắc dùng mật khẩu mới', async () => {
    window.history.replaceState(null, '', '/account/password')
    fakeApi({
      'GET /api/auth/me': () => jsonResponse(200, cashier),
      'POST /api/auth/change-password': () => noContentResponse(),
    })
    render(<App />)
    await screen.findByRole('heading', { name: 'Đổi mật khẩu' })

    fireEvent.change(screen.getByLabelText(/^Mật khẩu hiện tại/), { target: { value: 'cu-12345' } })
    fireEvent.change(screen.getByLabelText(/^Mật khẩu mới/), { target: { value: 'moi-12345' } })
    fireEvent.change(screen.getByLabelText(/^Nhập lại mật khẩu mới/), {
      target: { value: 'moi-12345' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Đổi mật khẩu' }))

    expect(await findLoginPage()).toBeInTheDocument()
    expect(screen.getByRole('status')).toHaveTextContent('Đã đổi mật khẩu')
  })

  it('không tới được máy chủ, máy chưa có người đăng nhập: báo mất mạng, Thử lại được', async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockRejectedValueOnce(new TypeError('Failed'))
      .mockImplementation(() => Promise.resolve(jsonResponse(200, owner)))
    vi.stubGlobal('fetch', fetchMock)
    render(<App />)

    fireEvent.click(await screen.findByRole('button', { name: 'Thử lại' }))

    expect(await screen.findByRole('heading', { name: 'Tổng quan' })).toBeInTheDocument()
  })

  // Mục 4.10, NT21: tắt máy chủ, đóng và mở lại app vẫn bán được
  it('không tới được máy chủ mà máy có người đăng nhập lần trước: vào app bằng người đó', async () => {
    await signedInUserCopy.save(cashier)
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed')))

    render(<App />)

    expect(await screen.findByRole('heading', { name: 'Tổng quan' })).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument()
  })
})
