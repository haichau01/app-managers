import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, problemResponse, sentBody } from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { draftOrderStore } from './infrastructure/draftOrderStore'
import { orderDetail, salesCatalog as catalog, salesProduct } from './salesTestData'

const catalogPath = 'GET /api/car-wash/sales/catalog'
const draftsPath = 'POST /api/car-wash/orders/drafts'

beforeEach(async () => {
  await draftOrderStore.clear(signedInUserId)
})

afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

async function addCarWashTwice() {
  fireEvent.click(await screen.findByRole('button', { name: 'Thêm Rửa xe máy' }))
  fireEvent.click(screen.getByRole('button', { name: 'Thêm Rửa xe máy' }))
}

function cart() {
  return screen.getByRole('region', { name: 'Giỏ hàng' })
}

// M03, M04 (F09–F14, NT01)
describe('tạo đơn hàng', () => {
  it('bấm + hai lần thì một dòng số lượng 2, tổng tính ngay', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    await addCarWashTwice()

    // getByRole báo lỗi nếu có hơn một dòng
    expect(within(cart()).getByRole('listitem')).toHaveTextContent('Số lượng 2')
    expect(within(cart()).getByText('Khách phải trả').nextSibling).toHaveTextContent('100.000đ')
  })

  it('màn rộng mở trang giỏ hàng thì về M03, nơi giỏ hàng là cột phải', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    vi.spyOn(window, 'matchMedia').mockReturnValue({ matches: true } as MediaQueryList)

    const router = renderApp('CASHIER', '/orders/new/cart')

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/orders/new')
    })
  })

  it('gõ biển số rồi bấm thẳng Thanh toán, chưa bấm Xong, vẫn giữ biển số (F13)', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()
    fireEvent.click(within(cart()).getByRole('button', { name: /Khách lẻ/ }))

    fireEvent.change(within(cart()).getByLabelText('Số điện thoại'), { target: { value: '090' } })
    expect(within(cart()).queryByRole('link', { name: 'Thanh toán' })).not.toBeInTheDocument()
    fireEvent.change(within(cart()).getByLabelText('Số điện thoại'), { target: { value: '' } })
    fireEvent.change(within(cart()).getByLabelText('Biển số'), { target: { value: '59a-12345' } })
    fireEvent.click(within(cart()).getByRole('link', { name: 'Thanh toán' }))

    expect(await screen.findByText('Đơn mới · 59A-12345')).toBeInTheDocument()
  })

  it('thanh Xem đơn chỉ hiện khi đơn đã có hàng', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    await screen.findByRole('button', { name: 'Thêm Rửa xe máy' })
    expect(screen.queryByRole('link', { name: /Xem đơn/ })).not.toBeInTheDocument()

    fireEvent.click(screen.getByRole('button', { name: 'Thêm Rửa xe máy' }))
    expect(await screen.findByRole('link', { name: /Xem đơn/ })).toBeInTheDocument()
  })

  it('hàng hoá nhập giá khi bán mở bảng nhập đơn giá thay vì thêm ngay', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Thêm Sửa chữa' }))

    const sheet = screen.getByRole('dialog', { name: 'Sửa chữa' })
    expect(within(sheet).getByLabelText(/Đơn giá/)).toBeInTheDocument()
    expect(within(cart()).getByText('Chưa chọn hàng hoá/dịch vụ')).toBeInTheDocument()
  })

  it('thu ngân không thấy nút thêm hàng hoá mới', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    await screen.findByRole('button', { name: 'Thêm Rửa xe máy' })
    expect(screen.queryByRole('link', { name: '+ Thêm mới hàng hoá' })).not.toBeInTheDocument()
  })

  it('chủ tiệm thêm hàng hoá mới từ đơn thì có đường quay về đơn (F09)', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('OWNER', '/orders/new')

    expect(await screen.findByRole('link', { name: '+ Thêm mới hàng hoá' })).toHaveAttribute(
      'href',
      '/products/new?returnTo=%2Forders%2Fnew',
    )
  })

  it('hàng theo dõi kho hiện số tồn; hết hàng vẫn thêm được', async () => {
    const oil = salesProduct({ id: 3, name: 'Nhớt', unit: 'lít', stockQuantity: '24.5' })
    const glassWater = salesProduct({ id: 4, name: 'Nước kính', unit: 'chai', stockQuantity: '-2' })
    fakeApi({
      [catalogPath]: () =>
        jsonResponse(200, { ...catalog, products: [...catalog.products, oil, glassWater] }),
    })
    renderApp('CASHIER', '/orders/new')

    expect(await screen.findByText('Còn 24,5 lít')).toBeInTheDocument()
    expect(screen.getByText('Hết hàng (tồn −2 chai)')).toBeInTheDocument()
    expect(screen.getAllByText(/^Còn /)).toHaveLength(1)

    fireEvent.click(screen.getByRole('button', { name: 'Thêm Nước kính' }))
    expect(within(cart()).getByRole('listitem')).toHaveTextContent('Nước kính')
  })
})

// F38: đơn đang nhập lưu xuống máy sau mỗi thay đổi
describe('đơn đang nhập trên máy', () => {
  it('mở lại app thì hỏi tiếp tục đơn cũ, chọn tiếp tục thì còn nguyên hàng', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()
    await waitFor(async () => {
      expect((await draftOrderStore.load(signedInUserId))?.lines).toHaveLength(1)
    })
    // Đóng app rồi mở lại
    cleanup()

    renderApp('CASHIER', '/orders/new')
    fireEvent.click(await screen.findByRole('button', { name: 'Tiếp tục đơn đang nhập' }))

    // Danh mục đọc xong (và lưu bản sao trên máy) thì giỏ hàng mới hiện
    const reopenedCart = await screen.findByRole('region', { name: 'Giỏ hàng' })
    expect(within(reopenedCart).getByRole('listitem')).toHaveTextContent('Số lượng 2')
  })
})

describe('máy không lưu được đơn', () => {
  it('vẫn bán được với đơn mới và báo đơn chưa được giữ trên máy', async () => {
    vi.spyOn(draftOrderStore, 'load').mockRejectedValue(new Error('IndexedDB bị chặn'))
    vi.spyOn(draftOrderStore, 'save').mockRejectedValue(new Error('IndexedDB bị chặn'))
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    expect(await screen.findByText(/Không lưu được đơn trên máy này/)).toBeInTheDocument()
    expect(await screen.findByRole('button', { name: 'Thêm Rửa xe máy' })).toBeInTheDocument()
  })
})

// F14: Lưu tạm
describe('lưu tạm', () => {
  it('gửi đơn lên máy chủ rồi về danh sách Đang chờ', async () => {
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, catalog),
      [draftsPath]: () => jsonResponse(200, orderDetail()),
    })
    const router = renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()

    fireEvent.click(within(cart()).getByRole('button', { name: 'Lưu tạm' }))

    await waitFor(() => {
      expect(router.state.location.search).toBe('?tab=DRAFTS')
    })
    expect(sentBody(fetchMock, 'POST', '/api/car-wash/orders/drafts')).toMatchObject({
      version: null,
      lines: [{ productId: 1, quantity: '2', unitPrice: 50_000 }],
    })
  })

  it('giá vừa đổi thì báo và có nút tải lại hàng hoá', async () => {
    fakeApi({
      [catalogPath]: () => jsonResponse(200, catalog),
      [draftsPath]: () => problemResponse(409, 'PRICE_CHANGED'),
    })
    renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()

    fireEvent.click(within(cart()).getByRole('button', { name: 'Lưu tạm' }))

    expect(await within(cart()).findByText(/Giá hàng hoá vừa đổi/)).toBeInTheDocument()
    expect(within(cart()).getByRole('button', { name: 'Tải lại hàng hoá' })).toBeInTheDocument()
  })

  // 4.3 trường hợp 5: lần lưu đầu đã ghi mà không nhận phản hồi; Tải lại dùng id máy chủ gửi kèm
  it('xung đột phiên bản khi đơn chưa có trên máy thì tải lại theo id trong lỗi', async () => {
    fakeApi({
      [catalogPath]: () => jsonResponse(200, catalog),
      [draftsPath]: () =>
        jsonResponse(409, { status: 409, code: 'ORDER_VERSION_CONFLICT', orderId: 7 }),
      'GET /api/car-wash/orders/7': () => jsonResponse(200, orderDetail()),
    })
    renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()

    fireEvent.click(within(cart()).getByRole('button', { name: 'Lưu tạm' }))
    fireEvent.click(await within(cart()).findByRole('button', { name: 'Tải lại' }))

    expect(await within(cart()).findByRole('heading', { name: 'Đơn DH000007' })).toBeInTheDocument()
    expect(within(cart()).queryByText(/Đơn đã thay đổi/)).not.toBeInTheDocument()
  })
})
