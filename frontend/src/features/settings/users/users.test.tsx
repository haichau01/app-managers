import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { showOnDesktop } from '../../../test/showOnDesktop'
import type { UserSummary } from './usersApi'

const me: UserSummary = {
  id: signedInUserId,
  username: 'chutiem',
  lastName: 'Nguyễn Thị',
  firstName: 'Lan',
  fullName: 'Nguyễn Thị Lan',
  role: 'OWNER',
  status: 'ACTIVE',
}

const cashier: UserSummary = {
  id: 7,
  username: 'thungan',
  lastName: 'Trần',
  firstName: 'Bình',
  fullName: 'Trần Bình',
  role: 'CASHIER',
  status: 'ACTIVE',
}

const listUsers = () => jsonResponse(200, [me, cashier])

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

// M20, mục Người dùng (F37, T28–T30)
describe('danh sách người dùng', () => {
  it('hiện họ tên đầy đủ, tên đăng nhập, vai trò; chỉ người bị khoá có nhãn trạng thái', async () => {
    const locked = { ...cashier, id: 8, fullName: 'Lê Tú', status: 'LOCKED' as const }
    fakeApi({ 'GET /api/users': () => jsonResponse(200, [me, cashier, locked]) })
    renderApp('OWNER', '/settings/users')

    const card = await screen.findByRole('link', { name: /Trần Bình/ })
    expect(card).toHaveTextContent('thungan · Thu ngân')
    expect(card).not.toHaveTextContent('Đang dùng')
    expect(screen.getByRole('link', { name: /Lê Tú/ })).toHaveTextContent('Đã khoá')
    expect(card).toHaveAttribute('href', '/settings/users/7')
    expect(screen.getByRole('link', { name: 'Thêm người dùng' })).toHaveAttribute(
      'href',
      '/settings/users/new',
    )
  })

  it('máy tính: nút ⋯ khoá ngay tại danh sách, vẫn hỏi xác nhận (M20, 1.40)', async () => {
    showOnDesktop()
    const fetchMock = fakeApi({
      'GET /api/users': listUsers,
      'POST /api/users/7/lock': () => noContentResponse(),
    })
    renderApp('OWNER', '/settings/users')

    fireEvent.click(await screen.findByRole('button', { name: 'Việc với Trần Bình' }))
    expect(screen.getByRole('link', { name: 'Đặt lại mật khẩu' })).toHaveAttribute(
      'href',
      '/settings/users/7/reset-password',
    )
    fireEvent.click(screen.getByRole('button', { name: 'Khoá' }))
    expect(fetchMock.mock.calls.some(([path]) => path === '/api/users/7/lock')).toBe(false)
    fireEvent.click(screen.getByRole('button', { name: 'Khoá tài khoản' }))

    expect(await screen.findByText('Đã khoá tài khoản.')).toBeInTheDocument()
    expect(fetchMock.mock.calls.some(([path]) => path === '/api/users/7/lock')).toBe(true)
    // Không tự khoá mình (T29)
    expect(
      screen.queryByRole('button', { name: /Việc với Nguyễn Thị Lan/ }),
    ).not.toBeInTheDocument()
  })
})

describe('thêm người dùng', () => {
  function fillForm(password = 'mat-khau-123', confirm = password) {
    fireEvent.change(screen.getByLabelText('Họ và tên đệm'), { target: { value: 'Lê' } })
    fireEvent.change(screen.getByLabelText(/^Tên \*/), { target: { value: 'An' } })
    fireEvent.change(screen.getByLabelText(/^Tên đăng nhập/), { target: { value: 'lean' } })
    fireEvent.change(screen.getByLabelText(/^Mật khẩu/), { target: { value: password } })
    fireEvent.change(screen.getByLabelText(/^Nhập lại mật khẩu/), { target: { value: confirm } })
  }

  it('gửi đủ thông tin, mặc định là thu ngân, xong sang trang người vừa thêm', async () => {
    const added: UserSummary = {
      id: 9,
      username: 'lean',
      lastName: 'Lê',
      firstName: 'An',
      fullName: 'Lê An',
      role: 'CASHIER',
      status: 'ACTIVE',
    }
    const fetchMock = fakeApi({
      'POST /api/users': () => jsonResponse(201, { id: 9 }),
      'GET /api/users': () => jsonResponse(200, [me, cashier, added]),
    })
    const router = renderApp('OWNER', '/settings/users/new')

    fillForm()
    fireEvent.click(screen.getByRole('button', { name: 'Thêm người dùng' }))

    expect(await screen.findByText('Đã thêm người dùng.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/settings/users/9')
    expect(sentBody(fetchMock, 'POST', '/api/users')).toEqual({
      username: 'lean',
      lastName: 'Lê',
      firstName: 'An',
      password: 'mat-khau-123',
      role: 'CASHIER',
    })
  })

  // Bảng 2.2 (sửa ở 1.33): chủ tiệm chỉ tạo mới thu ngân; cấp cao nhất tạo cả chủ tiệm
  it.each([
    ['OWNER', ['Thu ngân']],
    ['SUPER_ADMIN', ['Thu ngân', 'Chủ tiệm', 'Quản trị']],
    ['ADMINISTRATOR', ['Thu ngân', 'Chủ tiệm', 'Quản trị']],
  ] as const)('%s chọn được vai trò %j', (role, labels) => {
    fakeApi({})
    renderApp(role, '/settings/users/new')

    const options = screen.getAllByRole('radio').map((radio) => radio.closest('label')?.textContent)
    expect(options).toEqual(labels)
  })

  it('nhập lại mật khẩu không giống thì báo dưới ô, không gọi máy chủ', () => {
    const fetchMock = fakeApi({})
    renderApp('OWNER', '/settings/users/new')

    fillForm('mat-khau-123', 'mat-khau-456')
    fireEvent.click(screen.getByRole('button', { name: 'Thêm người dùng' }))

    expect(screen.getByText('Hai lần nhập mật khẩu chưa giống nhau')).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('tên đăng nhập đã có thì báo dưới ô tên đăng nhập', async () => {
    fakeApi({ 'POST /api/users': () => problemResponse(409, 'USERNAME_TAKEN') })
    renderApp('OWNER', '/settings/users/new')

    fillForm()
    fireEvent.click(screen.getByRole('button', { name: 'Thêm người dùng' }))

    expect(await screen.findByText('Tên đăng nhập này đã có người dùng')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Tên đăng nhập/)).toHaveFocus()
  })
})

describe('chi tiết người dùng', () => {
  it('khoá hỏi xác nhận rồi mới gửi', async () => {
    const fetchMock = fakeApi({
      'GET /api/users': listUsers,
      'POST /api/users/7/lock': () => noContentResponse(),
    })
    renderApp('OWNER', '/settings/users/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Khoá' }))
    const confirm = screen.getByRole('region', { name: 'Xác nhận khoá' })
    expect(fetchMock).toHaveBeenCalledTimes(1)
    fireEvent.click(within(confirm).getByRole('button', { name: 'Khoá tài khoản' }))

    expect(await screen.findByText('Đã khoá tài khoản.')).toBeInTheDocument()
    expect(fetchMock.mock.calls.some(([path]) => path === '/api/users/7/lock')).toBe(true)
  })

  it('máy chủ báo chủ tiệm cuối cùng thì hiện câu báo', async () => {
    const otherOwner = { ...cashier, role: 'OWNER' as const }
    fakeApi({
      'GET /api/users': () => jsonResponse(200, [me, otherOwner]),
      'POST /api/users/7/lock': () => problemResponse(409, 'LAST_OWNER'),
    })
    renderApp('OWNER', '/settings/users/7')

    fireEvent.click(await screen.findByRole('button', { name: 'Khoá' }))
    fireEvent.click(screen.getByRole('button', { name: 'Khoá tài khoản' }))

    expect(
      await screen.findByText('Tiệm phải còn ít nhất một chủ tiệm đang dùng'),
    ).toBeInTheDocument()
  })

  // T29: không tự khoá, tự đặt lại mật khẩu của mình
  it('tài khoản của mình không có Khoá và Đặt lại mật khẩu', async () => {
    fakeApi({ 'GET /api/users': listUsers })
    renderApp('OWNER', `/settings/users/${String(signedInUserId)}`)

    expect(await screen.findByText(/Đây là tài khoản của bạn/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Khoá' })).not.toBeInTheDocument()
    expect(screen.queryByRole('link', { name: 'Đặt lại mật khẩu' })).not.toBeInTheDocument()
  })

  it('người không có trong danh sách thì báo không tìm thấy', async () => {
    fakeApi({ 'GET /api/users': listUsers })
    renderApp('OWNER', '/settings/users/999')

    expect(await screen.findByText('Không tìm thấy người dùng này.')).toBeInTheDocument()
  })
})

describe('sửa người dùng', () => {
  // Bảng 2.2 (1.37): chỉ cấp cao nhất đổi vai trò
  it.each([signedInUserId, cashier.id])('chủ tiệm không đổi được vai trò của ai', async (id) => {
    fakeApi({ 'GET /api/users': listUsers })
    renderApp('OWNER', `/settings/users/${String(id)}/edit`)

    expect(await screen.findByRole('radio', { name: 'Chủ tiệm' })).toBeDisabled()
    expect(screen.getByText('Vai trò chỉ quản trị cấp cao nhất đổi được.')).toBeInTheDocument()
  })

  it('gửi họ tên và vai trò, họ trống thì gửi null', async () => {
    const fetchMock = fakeApi({
      'GET /api/users': listUsers,
      'PUT /api/users/7': () => noContentResponse(),
    })
    const router = renderApp('SUPER_ADMIN', '/settings/users/7/edit')

    fireEvent.change(await screen.findByLabelText('Họ và tên đệm'), { target: { value: ' ' } })
    fireEvent.click(screen.getByRole('radio', { name: 'Chủ tiệm' }))
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    await vi.waitFor(() => {
      expect(router.state.location.pathname).toBe('/settings/users/7')
    })
    expect(sentBody(fetchMock, 'PUT', '/api/users/7')).toEqual({
      lastName: null,
      firstName: 'Bình',
      role: 'OWNER',
    })
  })

  // Nút tài khoản lấy họ tên từ phiên: sửa tên của mình xong phải đọc lại phiên mới hiện tên mới
  it('sửa họ tên của chính mình thì đọc lại người đăng nhập', async () => {
    fakeApi({
      'GET /api/users': listUsers,
      [`PUT /api/users/${String(signedInUserId)}`]: () => noContentResponse(),
    })
    const refreshUser = vi.fn(() => Promise.resolve())
    renderApp('OWNER', `/settings/users/${String(signedInUserId)}/edit`, refreshUser)

    fireEvent.change(await screen.findByLabelText(/^Tên \*/), { target: { value: 'Mai' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText('Đã lưu thông tin người dùng.')).toBeInTheDocument()
    expect(refreshUser).toHaveBeenCalledOnce()
  })

  it('sửa người khác thì không đọc lại người đăng nhập', async () => {
    fakeApi({
      'GET /api/users': listUsers,
      'PUT /api/users/7': () => noContentResponse(),
    })
    const refreshUser = vi.fn(() => Promise.resolve())
    renderApp('OWNER', '/settings/users/7/edit', refreshUser)

    fireEvent.change(await screen.findByLabelText(/^Tên \*/), { target: { value: 'Minh' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText('Đã lưu thông tin người dùng.')).toBeInTheDocument()
    expect(refreshUser).not.toHaveBeenCalled()
  })
})

describe('đặt lại mật khẩu', () => {
  // Bảng 2.2 (1.37)
  it.each(['/settings/users/7', '/settings/users/7/reset-password'])(
    'chủ tiệm không đặt lại được mật khẩu của chủ tiệm khác: %s',
    async (path) => {
      fakeApi({ 'GET /api/users': () => jsonResponse(200, [me, { ...cashier, role: 'OWNER' }]) })
      renderApp('OWNER', path)

      expect(await screen.findByText(/chỉ quản trị cấp cao nhất đặt lại được/)).toBeInTheDocument()
      expect(screen.queryByRole('link', { name: 'Đặt lại mật khẩu' })).not.toBeInTheDocument()
      expect(screen.queryByLabelText(/^Mật khẩu mới/)).not.toBeInTheDocument()
    },
  )

  it('cấp cao nhất đặt lại được mật khẩu của chủ tiệm', async () => {
    fakeApi({ 'GET /api/users': () => jsonResponse(200, [{ ...cashier, role: 'OWNER' }]) })
    renderApp('SUPER_ADMIN', '/settings/users/7')

    expect(await screen.findByRole('link', { name: 'Đặt lại mật khẩu' })).toBeInTheDocument()
  })

  it('gửi một mật khẩu, xong về chi tiết và nhắc báo cho người đó', async () => {
    const fetchMock = fakeApi({
      'GET /api/users': listUsers,
      'POST /api/users/7/reset-password': () => noContentResponse(),
    })
    renderApp('OWNER', '/settings/users/7/reset-password')

    fireEvent.change(await screen.findByLabelText(/^Mật khẩu mới/), {
      target: { value: 'moi-12345' },
    })
    fireEvent.change(screen.getByLabelText(/^Nhập lại mật khẩu mới/), {
      target: { value: 'moi-12345' },
    })
    fireEvent.click(screen.getByRole('button', { name: 'Đặt lại mật khẩu' }))

    expect(await screen.findByText(/Đã đặt lại mật khẩu/)).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', '/api/users/7/reset-password')).toEqual({
      newPassword: 'moi-12345',
    })
  })
})
