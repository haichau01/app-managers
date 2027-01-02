import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import type { CarWashRole, UserRole } from '../features/auth/userRole'
import { accountMenuItems, bottomMenus, moreMenuItems, topMenus, type MenuItem } from './menus'
import { appPages, canOpen, menuPages } from './pages'
import { fakeApi, jsonResponse } from '../test/fakeApi'
import { renderApp } from '../test/renderApp'

// Mở app đã đăng nhập; trang nào gọi máy chủ thì chỉ hiện trạng thái lỗi, test chỉ xem menu và khung trang
function openApp(role: UserRole, path = '/') {
  renderApp(role, path)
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

  // Nhãn ngắn "Tài khoản" cho vừa một dòng; trang vẫn tên Tài khoản tôi (mục 3.2, 1.29)
  it('thu ngân: menu dưới có Khách hàng và Tài khoản', () => {
    openApp('CASHIER')

    expect(menuLabels('Menu dưới')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Tạo đơn',
      'Khách hàng',
      'Tài khoản',
    ])
  })

  // Mục 3.2 (sửa ở 1.39): menu một hàng, mục ít dùng trong nút Thêm ▾
  it('chủ tiệm: menu ngang có các mục chính, nút Thêm và nút Tạo đơn hàng ở cuối', () => {
    openApp('OWNER')

    expect(menuLabels('Menu ngang')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Khách hàng',
      'Sổ quỹ',
      'Báo cáo',
      'Tạo đơn hàng',
    ])
  })

  it('chủ tiệm: nút Thêm trên menu ngang mở Danh mục, Hàng hoá, Tồn kho, Thùng rác', () => {
    openApp('OWNER')
    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    const toggle = within(menu).getByRole('button', { name: 'Thêm' })

    fireEvent.click(toggle)

    expect(toggle).toHaveAttribute('aria-expanded', 'true')
    expect(menuLabels('Menu ngang')).toEqual([
      'Tổng quan',
      'Đơn hàng',
      'Khách hàng',
      'Sổ quỹ',
      'Báo cáo',
      'Danh mục',
      'Hàng hoá',
      'Tồn kho',
      'Thùng rác',
      'Tạo đơn hàng',
    ])
  })

  it('nút Thêm sáng khi đang ở một trang trong đó', () => {
    openApp('OWNER', '/products')

    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    expect(within(menu).getByRole('button', { name: 'Thêm · Hàng hoá' })).toHaveClass('active')
  })

  // Mục 3.2 (1.15, T27): Tài khoản tôi trên máy tính thay bằng nút tài khoản góc phải
  it('thu ngân: menu ngang có Tạo đơn hàng ở cuối, không có nút Thêm', () => {
    openApp('CASHIER')

    expect(
      within(screen.getByRole('navigation', { name: 'Menu ngang' })).queryByRole('button', {
        name: 'Thêm',
      }),
    ).not.toBeInTheDocument()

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
      'Danh mục',
      'Hàng hoá',
      'Khách hàng',
      'Tồn kho',
      'Báo cáo',
      'Thùng rác',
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

  it('chủ tiệm: nút tài khoản góc phải có chữ cái đầu và tên, mở họ tên, vai trò, Cài đặt, Đổi mật khẩu, Đăng xuất (T27, 1.28)', () => {
    openApp('OWNER')
    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    const toggle = within(menu).getByRole('button', { name: 'Tài khoản Lan' })
    expect(toggle).toHaveAttribute('aria-expanded', 'false')
    expect(toggle).toHaveTextContent('LLan')

    fireEvent.click(toggle)

    expect(toggle).toHaveAttribute('aria-expanded', 'true')
    expect(within(menu).getByText('Nguyễn Thị Lan')).toBeVisible()
    expect(within(menu).getByText('Chủ tiệm')).toBeVisible()
    expect(within(menu).getByRole('link', { name: 'Cài đặt' })).toBeVisible()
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
    // Cài đặt chỉ chủ tiệm (bảng 2.2)
    expect(
      within(menu).queryByRole('link', { name: 'Cài đặt', hidden: true }),
    ).not.toBeInTheDocument()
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

  it('trang con vẫn đánh dấu mục cha', () => {
    openApp('OWNER', '/reports/products')

    const menu = screen.getByRole('navigation', { name: 'Menu ngang' })
    expect(within(menu).getByRole('link', { name: 'Báo cáo' })).toHaveClass('active')
    expect(within(menu).getByRole('link', { name: 'Tổng quan' })).not.toHaveClass('active')
  })
})

describe('trang', () => {
  it.each(['/cashbook', '/more', '/settings', '/reports', '/products', '/inventory'])(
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

// Mục 3.2: chuyển phần ngay ở đầu trang trên điện thoại
describe('dải nút chuyển phần', () => {
  const property = { id: 1, code: 'KA', name: 'Khu A', underMaintenanceSince: null }

  function fakeAccess(isSuperAdmin: boolean, properties: readonly unknown[]) {
    fakeApi({
      'GET /api/rental/access': () => jsonResponse(200, { isSuperAdmin, properties }),
    })
  }

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('quản trị thấy cả ba phần, trang Quản trị gom cài đặt hai bên và sao lưu', async () => {
    fakeAccess(true, [property])
    openApp('ADMINISTRATOR', menuPages.administration.path)

    await screen.findByRole('navigation', { name: 'Chuyển phần' })
    expect(menuLabels('Chuyển phần')).toEqual(['Quản trị', 'Rửa xe', 'Nhà trọ'])
    const main = within(screen.getByRole('main'))
    expect(main.getByRole('link', { name: /Người dùng rửa xe/ })).toBeInTheDocument()
    expect(main.getByRole('link', { name: /Người quản lý nhà trọ/ })).toBeInTheDocument()
    expect(main.getByRole('link', { name: /Sao lưu dữ liệu/ })).toBeInTheDocument()
  })

  it('chủ tiệm được giao nhà trọ chỉ thấy Rửa xe, Nhà trọ', async () => {
    fakeAccess(false, [property])
    openApp('OWNER')

    await screen.findByRole('navigation', { name: 'Chuyển phần' })
    expect(menuLabels('Chuyển phần')).toEqual(['Rửa xe', 'Nhà trọ'])
  })

  it('chủ tiệm không mở được trang Quản trị', () => {
    openApp('OWNER', menuPages.administration.path)

    expect(screen.queryByRole('heading', { level: 1, name: 'Quản trị' })).not.toBeInTheDocument()
  })
})

// Mục 17.2: quản lý khu không vào rửa xe; các màn phòng trọ test ở features/rental/rental.test.tsx
describe('quản lý khu', () => {
  it('mở đường dẫn rửa xe thì về phòng trọ, không có menu rửa xe', () => {
    const router = renderApp('PROPERTY_MANAGER', appPages.orders.path)

    expect(router.state.location.pathname).toBe('/rental')
    expect(menuLabels('Menu dưới')).toEqual(['Phòng', 'Thêm'])
  })

  it('trang Thêm có đăng xuất, không có Cài đặt hay Rửa xe', () => {
    renderApp('PROPERTY_MANAGER', '/rental/more')

    const main = within(screen.getByRole('main'))
    expect(main.getByRole('button', { name: 'Đăng xuất' })).toBeInTheDocument()
    expect(main.getAllByRole('link').map((link) => link.textContent)).toEqual(['Đổi mật khẩu'])
  })
})

// Quyền mở trang (pages.ts) và menu theo mục 3.2 (menus.ts) khai ở hai nơi: mục nào hiện ra thì phải mở được
describe('menu khớp quyền mở trang', () => {
  const pageByPath = new Map<string, { readonly allowedRoles: readonly UserRole[] }>(
    [...Object.values(appPages), ...Object.values(menuPages)].map((page) => [page.path, page]),
  )

  function visibleItems(role: CarWashRole): MenuItem[] {
    const roleMenus = [bottomMenus[role], topMenus[role]]
    const items = roleMenus.flatMap((menu) => [...menu.before, menu.createOrder, ...menu.after])
    if (canOpen(menuPages.more, role)) items.push(...moreMenuItems)
    if (canOpen(menuPages.account, role)) items.push(...accountMenuItems)
    return items
  }

  it.each<CarWashRole>(['OWNER', 'CASHIER', 'SUPER_ADMIN'])(
    '%s mở được mọi mục mình thấy',
    (role) => {
      for (const item of visibleItems(role)) {
        const page = pageByPath.get(item.path)
        expect(page, item.path).toBeDefined()
        expect(page && canOpen(page, role), item.label).toBe(true)
      }
    },
  )
})
