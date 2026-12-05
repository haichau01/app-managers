import { fireEvent, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../test/fakeApi'
import { renderApp } from '../../test/renderApp'

const savedShop = { name: 'Rửa xe Hải Châu', address: null, phone: '0901 234 567' }

afterEach(() => {
  vi.unstubAllGlobals()
})

async function openShopSettings() {
  renderApp('OWNER', '/settings/shop')
  return screen.findByLabelText(/^Tên tiệm/)
}

// M20, Thông tin tiệm (F37)
describe('ShopSettingsPage', () => {
  it('hiện thông tin đã lưu, lưu lại thì gửi ô trống là null và báo đã lưu', async () => {
    const fetchMock = fakeApi({
      'GET /api/settings/shop': () => jsonResponse(200, savedShop),
      'PUT /api/settings/shop': () => noContentResponse(),
    })
    const nameInput = await openShopSettings()
    expect(nameInput).toHaveValue('Rửa xe Hải Châu')
    expect(screen.getByLabelText('Số điện thoại')).toHaveValue('0901 234 567')

    fireEvent.change(screen.getByLabelText('Địa chỉ'), { target: { value: '12 Lê Lợi' } })
    fireEvent.change(screen.getByLabelText('Số điện thoại'), { target: { value: '  ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText('Đã lưu thông tin tiệm.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', '/api/settings/shop')).toEqual({
      name: 'Rửa xe Hải Châu',
      address: '12 Lê Lợi',
      phone: null,
    })
  })

  it('tên tiệm trống thì báo dưới ô, không gọi máy chủ', async () => {
    const fetchMock = fakeApi({ 'GET /api/settings/shop': () => jsonResponse(200, savedShop) })
    const nameInput = await openShopSettings()

    fireEvent.change(nameInput, { target: { value: ' ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(screen.getByText('Nhập tên tiệm')).toBeInTheDocument()
    expect(nameInput).toHaveFocus()
    expect(fetchMock).toHaveBeenCalledTimes(1)
  })

  it('máy chủ từ chối số điện thoại thì báo dưới ô số điện thoại', async () => {
    fakeApi({
      'GET /api/settings/shop': () => jsonResponse(200, savedShop),
      'PUT /api/settings/shop': () => problemResponse(400, 'INVALID_PHONE'),
    })
    await openShopSettings()

    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText(/Số điện thoại chỉ gồm số/)).toBeInTheDocument()
    expect(screen.getByLabelText('Số điện thoại')).toHaveFocus()
  })

  it('không tải được thì báo lỗi và cho thử lại', async () => {
    fakeApi({ 'GET /api/settings/shop': () => problemResponse(500, 'INTERNAL_ERROR') })
    renderApp('OWNER', '/settings/shop')

    expect(await screen.findByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })
})
