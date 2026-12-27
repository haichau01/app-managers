import { screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse } from '../../test/fakeApi'
import { renderApp } from '../../test/renderApp'

afterEach(() => {
  vi.unstubAllGlobals()
})

// M20: 5 mục; Hình thức thanh toán, Tài khoản và quỹ có ở giai đoạn 2 (13.1)
describe('SettingsLayout', () => {
  // Bảng 2.2 (1.46): nhật ký chỉ cấp cao nhất xem
  it('chủ tiệm không thấy mục Nhật ký, gõ thẳng đường dẫn cũng không vào được', () => {
    const fetchMock = fakeApi({})
    renderApp('OWNER', '/settings/audit-logs')

    expect(screen.getByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(
      within(screen.getByRole('navigation', { name: 'Mục cài đặt' })).queryByText('Nhật ký'),
    ).not.toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })

  it('cấp cao nhất thấy đủ 6 mục (M20, sửa ở 1.40)', () => {
    fakeApi({})
    renderApp('SUPER_ADMIN', '/settings')

    expect(screen.getByRole('heading', { level: 1, name: 'Cài đặt' })).toBeInTheDocument()
    const sections = within(screen.getByRole('navigation', { name: 'Mục cài đặt' }))
      .getAllByRole('link')
      // Mỗi dòng có tên mục và một dòng gợi ý; chỉ so tên mục
      .map((link) => link.querySelector('.settings-nav-title')?.textContent)
    expect(sections).toEqual([
      'Thông tin tiệm',
      'Hình thức thanh toán',
      'Tài khoản và quỹ',
      'Loại chi',
      'Người dùng',
      'Nhật ký',
    ])
  })

  it('mục Hình thức thanh toán mở màn của mục', () => {
    fakeApi({})
    renderApp('OWNER', '/settings/payment-methods')

    expect(screen.getByRole('heading', { name: 'Hình thức thanh toán' })).toBeInTheDocument()
  })

  it('trang mục có nút quay lại danh sách cho điện thoại', async () => {
    fakeApi({
      'GET /api/settings/shop': () =>
        jsonResponse(200, { name: 'Rửa xe', address: null, phone: null }),
    })
    renderApp('OWNER', '/settings/shop')

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Thông tin tiệm' }),
    ).toBeInTheDocument()
    // Dấu ‹ chỉ để nhìn nên tên đọc là "Cài đặt"; tìm trong nội dung chính vì menu cũng có mục "Cài đặt"
    const backLink = within(screen.getByRole('main')).getByRole('link', { name: 'Cài đặt' })
    expect(backLink).toHaveAttribute('href', '/settings')
  })

  // Bảng 2.2: thu ngân gõ thẳng đường dẫn cũng không vào được; máy chủ vẫn chặn API
  it('thu ngân mở mục cài đặt thì báo không có quyền, không gọi API', () => {
    const fetchMock = fakeApi({})
    renderApp('CASHIER', '/settings/shop')

    expect(screen.getByRole('heading', { level: 1, name: 'Không có quyền' })).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})
