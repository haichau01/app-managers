import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, problemResponse, sentBody } from '../../test/fakeApi'
import type { CurrentUser } from './authApi'
import { LoginPage } from './LoginPage'

const owner: CurrentUser = {
  userId: 1,
  firstName: 'Lan',
  fullName: 'Nguyễn Thị Lan',
  role: 'OWNER',
}

function renderLogin(notice?: string) {
  const onLoggedIn = vi.fn<(user: CurrentUser) => void>()
  render(<LoginPage notice={notice} onLoggedIn={onLoggedIn} />)
  return onLoggedIn
}

function fillAndSubmit(username: string, password: string) {
  fireEvent.change(screen.getByLabelText(/Tên đăng nhập/), { target: { value: username } })
  fireEvent.change(screen.getByLabelText(/^Mật khẩu/), { target: { value: password } })
  fireEvent.click(screen.getByRole('button', { name: 'Đăng nhập' }))
}

beforeEach(() => {
  localStorage.clear()
})

afterEach(() => {
  vi.unstubAllGlobals()
})

// M01, F01
describe('LoginPage', () => {
  it('đăng nhập đúng thì báo người đăng nhập cho app', async () => {
    const fetchMock = fakeApi({ 'POST /api/auth/login': () => jsonResponse(200, owner) })
    const onLoggedIn = renderLogin()

    fillAndSubmit('lan', 'mat-khau-dung')

    await vi.waitFor(() => {
      expect(onLoggedIn).toHaveBeenCalledWith(owner)
    })
    expect(sentBody(fetchMock, 'POST', '/api/auth/login')).toEqual({
      username: 'lan',
      password: 'mat-khau-dung',
      installationId: expect.stringMatching(/^[0-9a-f-]{36}$/) as unknown,
    })
  })

  it('hai ô trống thì báo dưới từng ô, không gọi máy chủ, đưa focus về ô đầu', () => {
    const fetchMock = fakeApi({})
    renderLogin()

    fillAndSubmit('  ', '')

    expect(screen.getByText('Nhập tên đăng nhập')).toBeInTheDocument()
    expect(screen.getByText('Nhập mật khẩu')).toBeInTheDocument()
    expect(screen.getByLabelText(/Tên đăng nhập/)).toHaveFocus()
    expect(screen.getByLabelText(/Tên đăng nhập/)).toHaveAccessibleDescription('Nhập tên đăng nhập')
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it.each([
    ['INVALID_CREDENTIALS', 400, 'Tên đăng nhập hoặc mật khẩu không đúng'],
    [
      'LOGIN_TEMPORARILY_LOCKED',
      403,
      'Đã nhập sai 5 lần. Thử lại sau 15 phút hoặc nhờ đặt lại mật khẩu',
    ],
    ['USER_LOCKED', 403, 'Tài khoản đã bị khoá, liên hệ chủ tiệm'],
    ['TOO_MANY_ATTEMPTS', 429, 'Thử quá nhiều lần. Đợi 15 phút rồi thử lại'],
  ])('máy chủ báo %s thì hiện đúng câu của M01', async (code, status, message) => {
    fakeApi({ 'POST /api/auth/login': () => problemResponse(status, code) })
    const onLoggedIn = renderLogin()

    fillAndSubmit('lan', 'mat-khau')

    expect(await screen.findByRole('alert')).toHaveTextContent(message)
    expect(screen.getByRole('button', { name: 'Đăng nhập' })).toBeEnabled()
    expect(onLoggedIn).not.toHaveBeenCalled()
  })

  it('mất mạng thì báo không kết nối được máy chủ', async () => {
    vi.stubGlobal('fetch', vi.fn<typeof fetch>().mockRejectedValue(new TypeError('Failed')))
    renderLogin()

    fillAndSubmit('lan', 'mat-khau')

    expect(await screen.findByRole('alert')).toHaveTextContent('Không kết nối được máy chủ')
  })

  it('đang gửi thì khoá nút để không bấm hai lần', () => {
    fakeApi({ 'POST /api/auth/login': () => new Promise<Response>(() => undefined) })
    renderLogin()

    fillAndSubmit('lan', 'mat-khau')

    expect(screen.getByRole('button', { name: 'Đang đăng nhập…' })).toBeDisabled()
  })

  it('nút Hiện cho xem mật khẩu đã gõ', () => {
    renderLogin()
    const password = screen.getByLabelText(/^Mật khẩu/)
    expect(password).toHaveAttribute('type', 'password')

    fireEvent.click(screen.getByRole('button', { name: 'Hiện mật khẩu' }))

    expect(password).toHaveAttribute('type', 'text')
    expect(screen.getByRole('button', { name: 'Ẩn mật khẩu' })).toBeInTheDocument()
  })

  it('Quên mật khẩu hướng dẫn nhờ người đặt lại', () => {
    renderLogin()

    fireEvent.click(screen.getByText('Quên mật khẩu'))

    expect(screen.getByText(/Thu ngân: nhờ chủ tiệm đặt lại mật khẩu/)).toBeVisible()
  })

  it('hiện câu báo vì sao phải đăng nhập lại', () => {
    renderLogin('Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.')

    expect(screen.getByRole('status')).toHaveTextContent('Phiên đăng nhập đã hết')
    expect(screen.getByRole('heading', { name: 'Quản lý rửa xe' })).toHaveFocus()
  })

  it('chưa có tên tiệm thì hiện tên app', () => {
    renderLogin()

    expect(screen.getByRole('heading', { name: 'Quản lý rửa xe' })).toBeInTheDocument()
    expect(document.title).toBe('Đăng nhập – Quản lý rửa xe')
  })
})
