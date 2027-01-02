import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../../test/fakeApi'
import { renderApp } from '../../../../test/renderApp'
import { showOnDesktop } from '../../../../test/showOnDesktop'
import type { CategorySummary } from '../categories/categoriesApi'
import type { ProductSummary } from './productsApi'

const carWash: CategorySummary = {
  id: 1,
  parentId: null,
  name: 'Rửa xe',
  sortOrder: 1,
  isHidden: false,
  onSaleProductCount: 2,
}
const motorbike: CategorySummary = { ...carWash, id: 11, parentId: 1, name: 'Xe máy' }
const oil: CategorySummary = { ...carWash, id: 2, name: 'Nhớt', sortOrder: 2 }

function product(overrides: Partial<ProductSummary>): ProductSummary {
  return {
    id: 4,
    code: 'SP000004',
    categoryId: 1,
    name: 'Trọn gói 7',
    unaccentedName: 'tron goi 7',
    salePrice: 100_000,
    discountType: 'PERCENT',
    discountAmount: null,
    discountPercent: '10',
    discountedPrice: 90_000,
    unit: 'lần',
    allowsFractionalQuantity: false,
    requiresPriceAtSale: false,
    costPrice: '0',
    isStockTracked: false,
    stockQuantity: '0',
    status: 'ON_SALE',
    hasSales: false,
    ...overrides,
  }
}

const package7 = product({})
const scooter = product({
  id: 5,
  code: 'SP000005',
  categoryId: 11,
  name: 'Tay ga',
  unaccentedName: 'tay ga',
  salePrice: 30_000,
  discountType: null,
  discountPercent: null,
  discountedPrice: 30_000,
})
const redOil = product({
  id: 6,
  code: 'SP000006',
  categoryId: 2,
  name: 'Nhớt Đỏ',
  unaccentedName: 'nhot do',
  salePrice: 280_000,
  discountType: 'AMOUNT',
  discountAmount: 10_000,
  discountPercent: null,
  discountedPrice: 270_000,
  unit: 'lít',
  allowsFractionalQuantity: true,
  costPrice: '185000.5',
  hasSales: true,
})
const oldOil = product({
  ...redOil,
  id: 7,
  code: 'SP000007',
  name: 'Nhớt cũ',
  status: 'DISCONTINUED',
})

const productsPath = '/api/car-wash/products'
const categoriesPath = '/api/car-wash/categories'

function catalogApi(extra: Readonly<Record<string, () => Response>> = {}) {
  return fakeApi({
    [`GET ${productsPath}`]: () => jsonResponse(200, [package7, scooter, redOil, oldOil]),
    [`GET ${categoriesPath}`]: () => jsonResponse(200, [carWash, motorbike, oil]),
    ...extra,
  })
}

function pageInput(): HTMLElement {
  return screen.getByRole('textbox', { name: 'Trang' })
}

function typePageAndPressEnter(text: string) {
  fireEvent.change(pageInput(), { target: { value: text } })
  const form = pageInput().closest('form')
  if (!form) {
    throw new Error('Ô số trang phải nằm trong form để Enter chuyển trang')
  }
  fireEvent.submit(form)
}

function productNames(): (string | null | undefined)[] {
  const list = screen.getByRole('list', { name: 'Danh sách hàng hoá' })
  return within(list)
    .getAllByRole('listitem')
    .map((item) => item.querySelector('.product-name')?.textContent)
}

afterEach(() => {
  vi.restoreAllMocks()
  vi.unstubAllGlobals()
})

// M11 (F05–F08)
describe('danh sách hàng hoá', () => {
  it('hiện hàng hoá đang bán với mã, giá sau giảm kèm giá gốc', async () => {
    catalogApi()
    renderApp('OWNER', '/products')

    await screen.findByRole('list', { name: 'Danh sách hàng hoá' })
    expect(productNames()).toEqual(['Trọn gói 7', 'Tay ga', 'Nhớt Đỏ'])
    const item = screen.getByText('Trọn gói 7').closest('li')
    expect(item).toHaveTextContent('SP000004')
    expect(item).toHaveTextContent('90.000đ (gốc 100.000đ)')
  })

  it('chia 50 hàng hoá mỗi trang, bấm Sau để xem phần còn lại', async () => {
    const many = Array.from({ length: 51 }, (_, index) =>
      product({ id: index + 1, name: `Hàng hoá ${String(index + 1)}` }),
    )
    fakeApi({
      [`GET ${productsPath}`]: () => jsonResponse(200, many),
      [`GET ${categoriesPath}`]: () => jsonResponse(200, [carWash]),
    })
    renderApp('OWNER', '/products')

    await screen.findByRole('list', { name: 'Danh sách hàng hoá' })
    expect(productNames()).toHaveLength(50)
    expect(pageInput()).toHaveValue('1')

    fireEvent.click(screen.getByRole('button', { name: 'Sau' }))

    expect(productNames()).toEqual(['Hàng hoá 51'])
    expect(screen.getByText(/Đang xem/)).toHaveTextContent('Đang xem 51–51 trong 51 hàng hoá')
    expect(screen.getByRole('button', { name: 'Sau' })).toBeDisabled()
    expect(screen.getByRole('button', { name: 'Cuối' })).toBeDisabled()
  })

  it('nhảy tới trang đã chọn, về trang đầu, tới trang cuối', async () => {
    const many = Array.from({ length: 151 }, (_, index) =>
      product({ id: index + 1, name: `Hàng hoá ${String(index + 1)}` }),
    )
    fakeApi({
      [`GET ${productsPath}`]: () => jsonResponse(200, many),
      [`GET ${categoriesPath}`]: () => jsonResponse(200, [carWash]),
    })
    renderApp('OWNER', '/products')
    await screen.findByRole('list', { name: 'Danh sách hàng hoá' })

    typePageAndPressEnter('3')
    expect(productNames()[0]).toBe('Hàng hoá 101')

    fireEvent.click(screen.getByRole('button', { name: 'Đầu' }))
    expect(productNames()[0]).toBe('Hàng hoá 1')
    expect(screen.getByRole('button', { name: 'Trước' })).toBeDisabled()

    fireEvent.click(screen.getByRole('button', { name: 'Cuối' }))
    expect(productNames()).toEqual(['Hàng hoá 151'])
  })

  it('gõ số trang quá lớn thì tới trang cuối, gõ chữ thì giữ trang đang xem', async () => {
    const many = Array.from({ length: 151 }, (_, index) =>
      product({ id: index + 1, name: `Hàng hoá ${String(index + 1)}` }),
    )
    fakeApi({
      [`GET ${productsPath}`]: () => jsonResponse(200, many),
      [`GET ${categoriesPath}`]: () => jsonResponse(200, [carWash]),
    })
    renderApp('OWNER', '/products')
    await screen.findByRole('list', { name: 'Danh sách hàng hoá' })

    typePageAndPressEnter('99')
    expect(productNames()).toEqual(['Hàng hoá 151'])
    expect(pageInput()).toHaveValue('4')

    typePageAndPressEnter('abc')
    expect(productNames()).toEqual(['Hàng hoá 151'])
    expect(pageInput()).toHaveValue('4')
  })

  it('M10 mở M11 lọc danh mục cha: gồm cả danh mục con, nút Thêm tự điền danh mục', async () => {
    catalogApi()
    renderApp('OWNER', '/products?category=1')

    await screen.findByRole('list', { name: 'Danh sách hàng hoá' })
    expect(productNames()).toEqual(['Trọn gói 7', 'Tay ga'])
    expect(screen.getByRole('button', { name: 'Rửa xe' })).toHaveAttribute('aria-pressed', 'true')
    expect(screen.getByRole('link', { name: 'Thêm mới hàng hoá' })).toHaveAttribute(
      'href',
      '/products/new?category=1',
    )

    fireEvent.click(
      within(screen.getByRole('group', { name: 'Danh mục con' })).getByRole('button', {
        name: 'Xe máy',
      }),
    )

    expect(productNames()).toEqual(['Tay ga'])
  })

  it('máy tính: lọc danh mục bằng ô chọn, có cả danh mục con', async () => {
    showOnDesktop()
    catalogApi()
    renderApp('OWNER', '/products')

    const categorySelect = await screen.findByRole('combobox', { name: 'Danh mục' })
    fireEvent.change(categorySelect, { target: { value: '11' } })
    expect(screen.getByRole('option', { name: 'Rửa xe › Xe máy' })).toHaveProperty('selected', true)
    expect(productNames()).toEqual(['Tay ga'])

    fireEvent.change(categorySelect, { target: { value: '' } })
    expect(productNames()).toContain('Trọn gói 7')
  })

  it('tìm không dấu và lọc Ngừng bán', async () => {
    catalogApi()
    renderApp('OWNER', '/products')

    fireEvent.change(await screen.findByLabelText('Tìm hàng hoá'), { target: { value: 'nhot' } })
    expect(productNames()).toEqual(['Nhớt Đỏ'])

    fireEvent.click(screen.getByRole('button', { name: 'Ngừng bán' }))
    expect(productNames()).toEqual(['Nhớt cũ'])
  })

  it('tiệm có hàng hoá nhưng không có hàng hoá ngừng bán thì nói đúng như vậy', async () => {
    catalogApi({ [`GET ${productsPath}`]: () => jsonResponse(200, [package7, scooter]) })
    renderApp('OWNER', '/products?status=DISCONTINUED')

    expect(await screen.findByText('Không có hàng hoá ngừng bán')).toBeInTheDocument()
  })

  it('chỉ còn hàng hoá ngừng bán thì tab Đang bán nói không có hàng hoá đang bán', async () => {
    catalogApi({ [`GET ${productsPath}`]: () => jsonResponse(200, [oldOil]) })
    renderApp('OWNER', '/products')

    expect(await screen.findByText('Không có hàng hoá đang bán')).toBeInTheDocument()
  })

  it('tiệm chưa có hàng hoá nào', async () => {
    catalogApi({ [`GET ${productsPath}`]: () => jsonResponse(200, []) })
    renderApp('OWNER', '/products')

    expect(await screen.findByText('Chưa có hàng hoá')).toBeInTheDocument()
  })

  it('thu ngân mở thì thấy không có quyền, không gọi API', async () => {
    const fetchMock = catalogApi()
    renderApp('CASHIER', '/products')

    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('thêm hàng hoá', () => {
  it('gửi đủ các ô, xem trước giá sau giảm, lưu xong về danh sách', async () => {
    const fetchMock = catalogApi({
      [`POST ${productsPath}`]: () => jsonResponse(201, { id: 9, code: 'SP000009' }),
    })
    const router = renderApp('OWNER', '/products/new?category=2')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), {
      target: { value: 'Nhớt Xanh' },
    })
    fireEvent.change(screen.getByLabelText(/^Giá bán/), { target: { value: '280.000' } })
    fireEvent.click(screen.getByLabelText('%'))
    fireEvent.change(screen.getByLabelText('Mức giảm (%)'), { target: { value: '10' } })
    fireEvent.change(screen.getByLabelText('Đơn vị'), { target: { value: 'lít' } })
    fireEvent.click(screen.getByRole('switch', { name: 'Cho phép số lượng lẻ' }))
    fireEvent.change(screen.getByLabelText(/^Giá vốn/), { target: { value: '185000,5' } })

    expect(screen.getByText('252.000đ')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText('Đã thêm SP000009 Nhớt Xanh.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/products')
    expect(sentBody(fetchMock, 'POST', productsPath)).toEqual({
      categoryId: 2,
      name: 'Nhớt Xanh',
      salePrice: 280_000,
      discountType: 'PERCENT',
      discountAmount: null,
      discountPercent: '10',
      unit: 'lít',
      allowsFractionalQuantity: true,
      requiresPriceAtSale: false,
      costPrice: '185000.5',
      status: 'ON_SALE',
    })
  })

  it('thiếu tên, giá bán thì báo dưới ô, không gửi', async () => {
    const fetchMock = catalogApi()
    renderApp('OWNER', '/products/new?category=1')

    fireEvent.click(await screen.findByRole('button', { name: 'Lưu' }))

    expect(await screen.findByText('Nhập tên hàng hoá')).toBeInTheDocument()
    expect(screen.getByText('Nhập giá bán')).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalledWith(
      productsPath,
      expect.objectContaining({ method: 'POST' }),
    )
  })

  it('trùng tên trong danh mục: cảnh báo vàng, vẫn lưu được (5.2)', async () => {
    catalogApi()
    renderApp('OWNER', '/products/new?category=1')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), {
      target: { value: 'trọn gói 7' },
    })

    expect(
      screen.getByText('Đã có hàng hoá cùng tên trong danh mục này. Vẫn lưu được.'),
    ).toBeInTheDocument()
  })

  it('bật Nhập giá khi bán thì ẩn giảm giá (F08, T34)', async () => {
    catalogApi()
    renderApp('OWNER', '/products/new?category=1')

    fireEvent.click(await screen.findByRole('switch', { name: 'Nhập giá khi bán' }))

    expect(screen.queryByText('Giảm giá')).not.toBeInTheDocument()
  })

  it('Lưu và thêm tiếp: form trống, giữ danh mục', async () => {
    catalogApi({ [`POST ${productsPath}`]: () => jsonResponse(201, { id: 9, code: 'SP000009' }) })
    const router = renderApp('OWNER', '/products/new?category=2')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), {
      target: { value: 'Nhớt Xanh' },
    })
    fireEvent.change(screen.getByLabelText(/^Giá bán/), { target: { value: '280000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và thêm tiếp' }))

    expect(
      await screen.findByText('Đã thêm SP000009 Nhớt Xanh. Nhập hàng hoá tiếp theo.'),
    ).toBeInTheDocument()
    expect(screen.getByLabelText(/^Tên hàng hoá/)).toHaveValue('')
    expect(screen.getByLabelText(/^Danh mục/)).toHaveValue('2')
    expect(router.state.location.pathname).toBe('/products/new')
  })

  it('máy chủ báo mức giảm sai thì báo dưới ô mức giảm', async () => {
    catalogApi({ [`POST ${productsPath}`]: () => problemResponse(400, 'INVALID_DISCOUNT') })
    renderApp('OWNER', '/products/new?category=1')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), { target: { value: 'Vá vỏ' } })
    fireEvent.change(screen.getByLabelText(/^Giá bán/), { target: { value: '50000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))

    expect(
      await screen.findByText('Giảm giá VNĐ từ 0 đến giá bán; giảm % từ 0 đến 100, tối đa 2 số lẻ'),
    ).toBeInTheDocument()
  })

  it('thoát khi chưa lưu thì hỏi lại; Ở lại giữ chữ đang gõ (M11)', async () => {
    catalogApi()
    const router = renderApp('OWNER', '/products/new?category=1')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), {
      target: { value: 'Đang gõ' },
    })
    clickBackToProducts()

    expect(
      await screen.findByText('Thay đổi chưa được lưu. Thoát thì mất các thay đổi này.'),
    ).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Ở lại' }))
    expect(router.state.location.pathname).toBe('/products/new')
    expect(screen.getByLabelText(/^Tên hàng hoá/)).toHaveValue('Đang gõ')
  })

  it('lưu bị máy chủ từ chối thì thoát vẫn hỏi lại', async () => {
    catalogApi({ [`POST ${productsPath}`]: () => problemResponse(400, 'INVALID_DISCOUNT') })
    renderApp('OWNER', '/products/new?category=1')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), { target: { value: 'Vá vỏ' } })
    fireEvent.change(screen.getByLabelText(/^Giá bán/), { target: { value: '50000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))
    await screen.findByText('Giảm giá VNĐ từ 0 đến giá bán; giảm % từ 0 đến 100, tối đa 2 số lẻ')
    clickBackToProducts()

    expect(
      await screen.findByText('Thay đổi chưa được lưu. Thoát thì mất các thay đổi này.'),
    ).toBeInTheDocument()
  })

  it('Lưu và thêm tiếp rồi gõ hàng hoá sau, thoát vẫn hỏi lại', async () => {
    catalogApi({ [`POST ${productsPath}`]: () => jsonResponse(201, { id: 9, code: 'SP000009' }) })
    renderApp('OWNER', '/products/new?category=2')

    fireEvent.change(await screen.findByLabelText(/^Tên hàng hoá/), {
      target: { value: 'Nhớt Xanh' },
    })
    fireEvent.change(screen.getByLabelText(/^Giá bán/), { target: { value: '280000' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu và thêm tiếp' }))
    await screen.findByText('Đã thêm SP000009 Nhớt Xanh. Nhập hàng hoá tiếp theo.')
    fireEvent.change(screen.getByLabelText(/^Tên hàng hoá/), { target: { value: 'Nhớt Đỏ' } })
    clickBackToProducts()

    expect(
      await screen.findByText('Thay đổi chưa được lưu. Thoát thì mất các thay đổi này.'),
    ).toBeInTheDocument()
  })
})

/** Nút quay lại ở đầu trang; menu cũng có mục Hàng hoá. */
function clickBackToProducts() {
  const backLink = screen
    .getAllByRole('link', { name: 'Hàng hoá' })
    .find((link) => link.classList.contains('page-back'))
  fireEvent.click(backLink ?? document.body)
}

describe('sửa và trang hàng hoá', () => {
  it('chạm vào ô số thì chọn hết số cũ để gõ đè (8.3)', async () => {
    catalogApi({ [`GET ${productsPath}/6`]: () => jsonResponse(200, redOil) })
    renderApp('OWNER', '/products/6/edit')

    const price = await screen.findByLabelText<HTMLInputElement>(/^Giá bán/)
    const cost = screen.getByLabelText<HTMLInputElement>(/^Giá vốn/)
    fireEvent.focus(price)
    fireEvent.focus(cost)

    expect([price.selectionStart, price.selectionEnd]).toEqual([0, price.value.length])
    expect([cost.selectionStart, cost.selectionEnd]).toEqual([0, cost.value.length])
  })

  it('Nhân đôi mở form thêm điền sẵn, tên có chữ bản sao', async () => {
    catalogApi()
    renderApp('OWNER', '/products/new?from=6')

    expect(await screen.findByLabelText(/^Tên/)).toHaveValue('Nhớt Đỏ (bản sao)')
    expect(screen.getByLabelText(/^Giá bán/)).toHaveValue('280.000')
  })

  it('form sửa điền sẵn; đổi giá có ghi chú; lưu gửi PUT', async () => {
    const fetchMock = catalogApi({
      [`GET ${productsPath}/6`]: () => jsonResponse(200, redOil),
      [`PUT ${productsPath}/6`]: noContentResponse,
    })
    renderApp('OWNER', '/products/6/edit')

    const price = await screen.findByLabelText(/^Giá bán/)
    expect(price).toHaveValue('280.000')
    expect(screen.getByLabelText(/^Giá vốn/)).toHaveValue('185.000,5')
    fireEvent.change(price, { target: { value: '290000' } })

    expect(screen.getByText('Chỉ áp dụng khi thêm vào đơn từ bây giờ.')).toBeInTheDocument()
    fireEvent.click(screen.getByRole('button', { name: 'Lưu' }))
    await vi.waitFor(() => {
      expect(sentBody(fetchMock, 'PUT', `${productsPath}/6`)).toMatchObject({
        salePrice: 290_000,
        discountType: 'AMOUNT',
        discountAmount: 10_000,
        costPrice: '185000.5',
      })
    })
  })

  it('đã có trong đơn thì không có nút Xoá, chỉ Ngừng bán (F06)', async () => {
    catalogApi({
      [`GET ${productsPath}/6`]: () => jsonResponse(200, redOil),
      [`POST ${productsPath}/6/discontinue`]: noContentResponse,
    })
    renderApp('OWNER', '/products/6')

    fireEvent.click(await screen.findByRole('button', { name: 'Ngừng bán' }))

    expect(await screen.findByText('Đã ngừng bán.')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Xoá hàng hoá' })).not.toBeInTheDocument()
  })

  it('quản trị xoá mềm được hàng đã có trong đơn (F06)', async () => {
    const fetchMock = catalogApi({
      [`GET ${productsPath}/6`]: () => jsonResponse(200, redOil),
      [`POST ${productsPath}/6/soft-delete`]: noContentResponse,
    })
    renderApp('ADMINISTRATOR', '/products/6')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hàng hoá' }))
    const confirm = screen.getByRole('region', { name: 'Xác nhận xoá' })
    expect(confirm).toHaveTextContent('hoá đơn và báo cáo cũ vẫn giữ nguyên')
    fireEvent.click(within(confirm).getByRole('button', { name: 'Xoá hàng hoá' }))

    expect(await screen.findByText('Đã xoá SP000006 Nhớt Đỏ.')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(
      `${productsPath}/6/soft-delete`,
      expect.objectContaining({ method: 'POST' }),
    )
  })

  it('chưa có trong đơn thì xoá được sau khi hỏi lại', async () => {
    catalogApi({
      [`GET ${productsPath}/4`]: () => jsonResponse(200, package7),
      [`DELETE ${productsPath}/4`]: noContentResponse,
    })
    const router = renderApp('OWNER', '/products/4')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá hàng hoá' }))
    const confirm = screen.getByRole('region', { name: 'Xác nhận xoá' })
    fireEvent.click(within(confirm).getByRole('button', { name: 'Xoá hàng hoá' }))

    expect(await screen.findByText('Đã xoá SP000004 Trọn gói 7.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/products')
  })
})

// M11 công tắc theo dõi tồn kho (F44, T35)
describe('theo dõi tồn kho', () => {
  it('bật theo dõi thì mở phiếu tồn ban đầu của hàng hoá đó (M24)', async () => {
    let isTracked = false
    const fetchMock = catalogApi({
      [`GET ${productsPath}/6`]: () => jsonResponse(200, { ...redOil, isStockTracked: isTracked }),
      [`POST ${productsPath}/6/start-stock-tracking`]: () => {
        isTracked = true
        return noContentResponse()
      },
    })
    const router = renderApp('OWNER', '/products/6')

    fireEvent.click(await screen.findByRole('button', { name: 'Bật theo dõi tồn kho' }))

    await waitFor(() => {
      expect(router.state.location.search).toBe('?kind=OPENING&productId=6')
    })
    expect(router.state.location.pathname).toBe('/inventory/documents/new')
    expect(fetchMock).toHaveBeenCalledWith(
      `${productsPath}/6/start-stock-tracking`,
      expect.objectContaining({ method: 'POST' }),
    )
  })

  it('còn tồn thì chưa tắt được', async () => {
    catalogApi({
      [`GET ${productsPath}/6`]: () =>
        jsonResponse(200, { ...redOil, isStockTracked: true, stockQuantity: '2.5', unit: 'lít' }),
    })
    renderApp('OWNER', '/products/6')

    expect(await screen.findByText(/Đang theo dõi, tồn 2,5 lít/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Tắt theo dõi tồn kho' })).toBeDisabled()
    expect(screen.getByText(/Chỉ tắt được khi tồn bằng 0/)).toBeInTheDocument()
  })

  it('tồn bằng 0 thì tắt được', async () => {
    let isTracked = true
    catalogApi({
      [`GET ${productsPath}/6`]: () =>
        jsonResponse(200, { ...redOil, isStockTracked: isTracked, stockQuantity: '0' }),
      [`POST ${productsPath}/6/stop-stock-tracking`]: () => {
        isTracked = false
        return noContentResponse()
      },
    })
    renderApp('OWNER', '/products/6')

    fireEvent.click(await screen.findByRole('button', { name: 'Tắt theo dõi tồn kho' }))

    expect(await screen.findByText('Đã tắt theo dõi tồn kho.')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Bật theo dõi tồn kho' })).toBeInTheDocument()
  })

  it('đang theo dõi thì giá vốn ở form sửa chỉ xem', async () => {
    catalogApi({
      [`GET ${productsPath}/6`]: () =>
        jsonResponse(200, { ...redOil, isStockTracked: true, stockQuantity: '5' }),
    })
    renderApp('OWNER', '/products/6/edit')

    const costPrice = await screen.findByLabelText(/Giá vốn một đơn vị/)
    expect(costPrice).toHaveAttribute('readonly')
    expect(screen.getByText(/giá vốn tự tính từ phiếu nhập/)).toBeInTheDocument()
  })
})
