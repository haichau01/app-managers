import { fireEvent, render, screen, within } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { describe, expect, it } from 'vitest'
import { SessionContext } from '../features/auth/session'
import type { UserRole } from '../features/auth/userRole'
import { accountMenuItems, bottomMenus, moreMenuItems, topMenus, type MenuItem } from './menus'
import { appPages, canOpen, menuPages } from './pages'
import { createAppRoutes } from './routes'

function openApp(role: UserRole, path = '/') {
  const router = createMemoryRouter(createAppRoutes(role), { initialEntries: [path] })
  const session = {
    user: { userId: 1, firstName: 'Lan', fullName: 'Nguyễn Thị Lan', role },
    endAfterPasswordChange: () => undefined,
    refreshUser: () => Promise.resolve(),
  }
  render(
    <SessionContext value={session}>
      <RouterProvider router={router} />
    </SessionContext>,
  )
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

  // Mục 3.2 (1.15, T27): Tài khoản tôi trên máy tính thay bằng nút tài khoản góc phải
  it('thu ngân: menu ngang có Tạo đơn hàng ở cuối', () => {
    openApp('CASHIER')

    expect(menuLabels('Menu ngang')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Khách hàng',
      'Tạo đơn hàng',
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
    ])
    expect(
      within(screen.getByRole('main')).getByRole('button', { name: 'Đăng xuất' }),
    ).toBeInTheDocument()
  })

  it('Tài khoản tôi của thu ngân có Đổi mật khẩu và nút Đăng xuất', () => {
    openApp('CASHIER', '/account')

    const main = screen.getByRole('main')
    expect(within(main).getByText('Nguyễn Thị Lan')).toBeInTheDocument()
    expect(within(main).getByRole('link', { name: 'Đổi mật khẩu' })).toBeInTheDocument()
    expect(within(main).getByRole('button', { name: 'Đăng xuất' })).toBeInTheDocument()
  })

  it('chủ tiệm: nút tài khoản góc phải có chữ cái đầu và tên, mở họ tên, Đổi mật khẩu, Đăng xuất (T27)', () => {
    openApp('OWNER')
    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    const toggle = within(menu).getByRole('button', { name: 'Tài khoản Lan' })
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(toggle).toHaveTextContent('LLan')

    fireEvent.click(toggle)

    expect(toggle).toHaveAttribute('aria-expanded', 'true')
    expect(within(menu).getByText('Nguyễn Thị Lan')).toBeVisible()
    expect(within(menu).getByRole('link', { name: 'Đổi mật khẩu' })).toBeVisible()
    expect(within(menu).getByRole('button', { name: 'Đăng xuất' })).toBeVisible()
  })

  it('menu tài khoản đóng khi bấm Esc và trả focus về nút tài khoản', () => {
    openApp('OWNER')
    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    const toggle = within(menu).getByRole('button', { name: 'Tài khoản Lan' })
    fireEvent.click(toggle)

    fireEvent.keyDown(document, { key: 'Escape' })

    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(toggle).toHaveFocus()
  })

  it('menu tài khoản đóng khi focus rời khỏi menu bằng phím Tab', () => {
    openApp('OWNER')
    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    const toggle = within(menu).getByRole('button', { name: 'Tài khoản Lan' })
    fireEvent.click(toggle)

    fireEvent.blur(toggle, { relatedTarget: within(menu).getByRole('link', { name: 'Tổng quan' }) })

    expect(toggle).toHaveAttribute('aria-expanded', 'false')
  })

  it('thu ngân: menu ngang có nút tài khoản như chủ tiệm, không còn mục Tài khoản tôi (T27)', () => {
    openApp('CASHIER')

    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    expect(within(menu).getByRole('button', { name: 'Tài khoản Lan' })).toBeInTheDocument()
    expect(within(menu).queryByRole('link', { name: 'Tài khoản tôi' })).not.toBeInTheDocument()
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
      expect(screen.getByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    },
  )

  it('Đổi mật khẩu là màn đã làm, không còn câu báo giai đoạn', () => {
    openApp('CASHIER', '/account/password')

    expect(screen.getByRole('heading', { name: 'Đổi mật khẩu' })).toBeInTheDocument()
    expect(screen.getByLabelText(/Mật khẩu hiện tại/)).toBeInTheDocument()
  })

  it('đường dẫn không có thì báo không tìm thấy', () => {
    openApp('OWNER', '/khong-co')

    expect(screen.getByRole('heading', { name: 'Không tìm thấy trang' })).toBeInTheDocument()
  })
})

describe('tiêu đề trang', () => {
  it('đặt tên tab và đưa focus về tiêu đề để trình đọc màn hình đọc trang mới', () => {
    openApp('OWNER', '/settings')

    expect(document.title).toBe('Cài đặt – Quản lý rửa xe')
    expect(screen.getByRole('heading', { name: 'Cài đặt' })).toHaveFocus()
  })
})

// Quyền mở trang (pages.ts) và menu theo mục 3.2 (menus.ts) khai ở hai nơi: mục nào hiện ra thì phải mở được
describe('menu khớp quyền mở trang', () => {
  const pageByPath = new Map<string, { readonly allowedRoles: readonly UserRole[] }>(
    [...Object.values(appPages), ...Object.values(menuPages)].map((page) => [page.path, page]),
  )

  function visibleItems(role: UserRole): MenuItem[] {
    const roleMenus = [bottomMenus[role], topMenus[role]]
    const items = roleMenus.flatMap((menu) => [...menu.before, menu.createOrder, ...menu.after])
    if (canOpen(menuPages.more, role)) items.push(...moreMenuItems)
    if (canOpen(menuPages.account, role)) items.push(...accountMenuItems)
    return items
  }

  it.each<UserRole>(['OWNER', 'CASHIER'])('%s mở được mọi mục mình thấy', (role) => {
    for (const item of visibleItems(role)) {
      const page = pageByPath.get(item.path)
      expect(page, item.path).toBeDefined()
      expect(page && canOpen(page, role), item.label).toBe(true)
    }
  })
})
