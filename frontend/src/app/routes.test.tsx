import { render, screen, within } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { describe, expect, it } from 'vitest'
import type { UserRole } from '../features/auth/userRole'
import { createAppRoutes } from './routes'

function openApp(role: UserRole, path = '/') {
  const router = createMemoryRouter(createAppRoutes(role), { initialEntries: [path] })
  render(<RouterProvider router={router} />)
}

function menuLabels(name: string): string[] {
  const menu = screen.getByRole('navigation', { name })
  return within(menu)
    .getAllByRole('link')
    .map((link) => link.textContent)
}

// Mục 3.2: menu theo vai trò và thiết bị
describe('menu', () => {
  it('chủ tiệm: menu dưới có Sổ quỹ và Thêm', () => {
    openApp('OWNER')

    expect(menuLabels('Menu dưới')).toEqual(['Tổng quan', 'Đơn hàng', 'Tạo đơn', 'Sổ quỹ', 'Thêm'])
  })

  it('thu ngân: menu dưới có Khách hàng và Tài khoản tôi', () => {
    openApp('CASHIER')

    expect(menuLabels('Menu dưới')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Tạo đơn',
      'Khách hàng',
      'Tài khoản tôi',
    ])
  })

  it('chủ tiệm: menu ngang có đủ mục quản lý và nút Tạo đơn hàng ở cuối', () => {
    openApp('OWNER')

    expect(menuLabels('Menu ngang')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Sản phẩm',
      'Tồn kho',
      'Khách hàng',
      'Sổ quỹ',
      'Báo cáo',
      'Cài đặt',
      'Tạo đơn hàng',
    ])
  })

  it('thu ngân: menu ngang có Tạo đơn hàng trước Tài khoản tôi', () => {
    openApp('CASHIER')

    expect(menuLabels('Menu ngang')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Khách hàng',
      'Tạo đơn hàng',
      'Tài khoản tôi',
    ])
  })

  it('mục Thêm của chủ tiệm', () => {
    openApp('OWNER', '/more')

    const items = within(screen.getByRole('main'))
      .getAllByRole('link')
      .map((link) => link.textContent)
    expect(items).toEqual([
      'Thư mục',
      'Sản phẩm',
      'Khách hàng',
      'Tồn kho',
      'Báo cáo',
      'Cài đặt',
      'Đổi mật khẩu',
      'Đăng xuất',
    ])
  })

  it('đánh dấu mục đang mở', () => {
    openApp('OWNER', '/orders/new')

    const menu = screen.getByRole('navigation', { name: 'Menu dưới' })
    expect(within(menu).getByRole('link', { name: 'Tạo đơn' })).toHaveAttribute(
      'aria-current',
      'page',
    )
    expect(within(menu).getByRole('link', { name: 'Đơn hàng' })).not.toHaveAttribute('aria-current')
  })
})

describe('trang', () => {
  it('trang chưa làm báo giai đoạn sẽ có', () => {
    openApp('OWNER', '/cashbook')

    expect(screen.getByRole('heading', { name: 'Sổ quỹ' })).toBeInTheDocument()
    expect(screen.getByText(/sẽ có ở giai đoạn 3/)).toBeInTheDocument()
  })

  it.each(['/cashbook', '/more', '/settings', '/reports', '/products'])(
    'thu ngân mở %s thì báo không có quyền',
    (path) => {
      openApp('CASHIER', path)

      expect(screen.getByText('Bạn không có quyền xem mục này')).toBeInTheDocument()
      expect(screen.queryByRole('heading')).not.toBeInTheDocument()
    },
  )

  it('đường dẫn không có thì báo không tìm thấy', () => {
    openApp('OWNER', '/khong-co')

    expect(screen.getByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })
})
