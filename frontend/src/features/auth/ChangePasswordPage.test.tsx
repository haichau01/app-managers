import { fireEvent, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, noContentResponse, problemResponse, sentBody } from '../../test/fakeApi'
import { ChangePasswordPage } from './ChangePasswordPage'
import { SessionContext } from './session'

function renderPage() {
  const endAfterPasswordChange = vi.fn<() => void>()
  render(
    <SessionContext
      value={{
        user: { userId: 2, firstName: 'Na', fullName: 'Trần Thị Na', role: 'CASHIER' },
        endAfterPasswordChange,
        refreshUser: () => Promise.resolve(),
      }}
    >
      <ChangePasswordPage />
    </SessionContext>,
  )
  return endAfterPasswordChange
}

function fillAndSubmit(current: string, next: string, confirm: string) {
  fireEvent.change(screen.getByLabelText(/^Mật khẩu hiện tại/), { target: { value: current } })
  fireEvent.change(screen.getByLabelText(/^Mật khẩu mới/), { target: { value: next } })
  fireEvent.change(screen.getByLabelText(/^Nhập lại mật khẩu mới/), { target: { value: confirm } })
  fireEvent.click(screen.getByRole('button', { name: 'Đổi mật khẩu' }))
}

afterEach(() => {
  vi.unstubAllGlobals()
})

// F01: đổi mật khẩu; máy chủ kết thúc mọi phiên (mục 11.3)
describe('ChangePasswordPage', () => {
  it('đổi xong thì về đăng nhập', async () => {
    const fetchMock = fakeApi({ 'POST /api/auth/change-password': () => noContentResponse() })
    const endAfterPasswordChange = renderPage()

    fillAndSubmit('cu-12345', 'moi-12345', 'moi-12345')

    await vi.waitFor(() => {
      expect(endAfterPasswordChange).toHaveBeenCalledOnce()
    })
    expect(sentBody(fetchMock, 'POST', '/api/auth/change-password')).toEqual({
      currentPassword: 'cu-12345',
      newPassword: 'moi-12345',
    })
  })

  it('nhập lại không giống thì báo dưới ô, không gọi máy chủ', () => {
    const fetchMock = fakeApi({})
    renderPage()

    fillAndSubmit('cu-12345', 'moi-12345', 'moi-54321')

    expect(screen.getByText('Hai lần nhập mật khẩu mới chưa giống nhau')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Nhập lại mật khẩu mới/)).toHaveFocus()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('mật khẩu hiện tại sai thì báo dưới ô đó', async () => {
    fakeApi({
      'POST /api/auth/change-password': () => problemResponse(400, 'CURRENT_PASSWORD_WRONG'),
    })
    const endAfterPasswordChange = renderPage()

    fillAndSubmit('sai-12345', 'moi-12345', 'moi-12345')

    expect(await screen.findByText('Mật khẩu hiện tại không đúng')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Mật khẩu hiện tại/)).toHaveFocus()
    expect(screen.getByLabelText(/^Mật khẩu hiện tại/)).toHaveAttribute('aria-invalid', 'true')
    expect(endAfterPasswordChange).not.toHaveBeenCalled()
  })

  it('mật khẩu mới quá ngắn theo máy chủ thì báo dưới ô mật khẩu mới', async () => {
    fakeApi({ 'POST /api/auth/change-password': () => problemResponse(400, 'PASSWORD_TOO_SHORT') })
    renderPage()

    fillAndSubmit('cu-12345', 'ngan', 'ngan')

    expect(await screen.findByText('Mật khẩu mới phải có ít nhất 8 ký tự')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Mật khẩu mới/)).toHaveFocus()
  })

  it('sai mật khẩu hiện tại lần thứ 5 thì báo khoá tạm (T22)', async () => {
    fakeApi({
      'POST /api/auth/change-password': () => problemResponse(403, 'LOGIN_TEMPORARILY_LOCKED'),
    })
    renderPage()

    fillAndSubmit('sai-12345', 'moi-12345', 'moi-12345')

    expect(await screen.findByRole('alert')).toHaveTextContent('Đã nhập sai 5 lần')
  })

  it('lỗi khác thì báo câu chung và cho bấm lại', async () => {
    fakeApi({ 'POST /api/auth/change-password': () => problemResponse(500, 'INTERNAL_ERROR') })
    renderPage()

    fillAndSubmit('cu-12345', 'moi-12345', 'moi-12345')

    expect(await screen.findByRole('alert')).toHaveTextContent('Chưa thực hiện được')
    expect(screen.getByRole('button', { name: 'Đổi mật khẩu' })).toBeEnabled()
  })
})
