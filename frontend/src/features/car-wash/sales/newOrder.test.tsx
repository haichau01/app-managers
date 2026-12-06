import { cleanup, fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, problemResponse, sentBody } from '../../../test/fakeApi'
import { renderApp, signedInUserId } from '../../../test/renderApp'
import { draftOrderStore } from './infrastructure/draftOrderStore'
import type { OrderDetail, SalesCatalog, SalesProduct } from './salesApi'

function product(overrides: Partial<SalesProduct> & Pick<SalesProduct, 'id' | 'name'>) {
  return {
    code: `SP${String(overrides.id).padStart(6, '0')}`,
    categoryId: 1,
    unaccentedName: overrides.name.toLowerCase(),
    salePrice: 50_000,
    discountType: null,
    discountAmount: null,
    discountPercent: null,
    discountedPrice: 50_000,
    unit: null,
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    ...overrides,
  } satisfies SalesProduct
}

const carWash = product({ id: 1, name: 'Rửa xe máy', unaccentedName: 'rua xe may' })
const repair = product({
  id: 2,
  name: 'Sửa chữa',
  unaccentedName: 'sua chua',
  salePrice: 0,
  discountedPrice: 0,
  requiresPriceAtSale: true,
})
const catalog: SalesCatalog = {
  categories: [{ id: 1, parentId: null, name: 'Rửa xe', sortOrder: 1 }],
  products: [carWash, repair],
}

const catalogPath = 'GET /api/car-wash/sales/catalog'
const draftsPath = 'POST /api/car-wash/orders/drafts'

function savedDraft(): OrderDetail {
  return {
    id: 7,
    orderCode: 'DH000007',
    invoiceCode: null,
    clientOrderId: 'client-1',
    status: 'DRAFT',
    version: 1,
    licensePlate: null,
    customerName: null,
    customerPhone: null,
    totalListAmount: 100_000,
    totalLineAmount: 100_000,
    orderDiscountType: null,
    orderDiscountPercent: null,
    orderDiscountAmount: 0,
    amountDue: 100_000,
    cashReceived: 0,
    changeAmount: 0,
    createdAt: '2026-12-06T03:00:00Z',
    createdByName: 'Lan',
    completedAt: null,
    collectedById: null,
    collectedByName: null,
    cancelledAt: null,
    cancelledByName: null,
    cancelReason: null,
    recreatedFromOrderId: null,
    lines: [],
    payments: [],
  }
}

beforeEach(async () => {
  await draftOrderStore.clear(signedInUserId)
})

afterEach(() => {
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
    expect(
      within(within(cart()).getByRole('listitem')).getByLabelText('Số lượng'),
    ).toHaveTextContent('2')
    expect(within(cart()).getByText('KHÁCH PHẢI TRẢ').nextSibling).toHaveTextContent('100.000đ')
  })

  it('sản phẩm nhập giá khi bán mở bảng nhập đơn giá thay vì thêm ngay', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Thêm Sửa chữa' }))

    const sheet = screen.getByRole('dialog', { name: 'Sửa chữa' })
    expect(within(sheet).getByLabelText(/Đơn giá/)).toBeInTheDocument()
    expect(within(cart()).getByText('Chưa chọn sản phẩm/dịch vụ')).toBeInTheDocument()
  })

  it('thu ngân không thấy nút thêm sản phẩm mới', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('CASHIER', '/orders/new')

    await screen.findByRole('button', { name: 'Thêm Rửa xe máy' })
    expect(screen.queryByRole('link', { name: '+ Thêm mới sản phẩm' })).not.toBeInTheDocument()
  })

  it('chủ tiệm thêm sản phẩm mới từ đơn thì có đường quay về đơn (F09)', async () => {
    fakeApi({ [catalogPath]: () => jsonResponse(200, catalog) })
    renderApp('OWNER', '/orders/new')

    expect(await screen.findByRole('link', { name: '+ Thêm mới sản phẩm' })).toHaveAttribute(
      'href',
      '/products/new?returnTo=%2Forders%2Fnew',
    )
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

    expect(
      within(within(cart()).getByRole('listitem')).getByLabelText('Số lượng'),
    ).toHaveTextContent('2')
  })
})

// F14: Lưu tạm
describe('lưu tạm', () => {
  it('gửi đơn lên máy chủ rồi về danh sách Đang chờ', async () => {
    const fetchMock = fakeApi({
      [catalogPath]: () => jsonResponse(200, catalog),
      [draftsPath]: () => jsonResponse(200, savedDraft()),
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

  it('giá vừa đổi thì báo và có nút tải lại sản phẩm', async () => {
    fakeApi({
      [catalogPath]: () => jsonResponse(200, catalog),
      [draftsPath]: () => problemResponse(409, 'PRICE_CHANGED'),
    })
    renderApp('CASHIER', '/orders/new')
    await addCarWashTwice()

    fireEvent.click(within(cart()).getByRole('button', { name: 'Lưu tạm' }))

    expect(await within(cart()).findByText(/Giá sản phẩm vừa đổi/)).toBeInTheDocument()
    expect(within(cart()).getByRole('button', { name: 'Tải lại sản phẩm' })).toBeInTheDocument()
  })
})
