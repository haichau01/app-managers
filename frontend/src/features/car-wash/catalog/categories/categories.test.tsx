import { fireEvent, screen, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import {
  fakeApi,
  jsonResponse,
  noContentResponse,
  problemResponse,
  sentBody,
} from '../../../../test/fakeApi'
import { renderApp } from '../../../../test/renderApp'
import type { CategorySummary } from './categoriesApi'

const carWash: CategorySummary = {
  id: 1,
  parentId: null,
  name: 'Rửa xe',
  sortOrder: 1,
  isHidden: false,
  onSaleProductCount: 13,
}
const motorbike: CategorySummary = {
  id: 11,
  parentId: 1,
  name: 'Xe máy',
  sortOrder: 1,
  isHidden: false,
  onSaleProductCount: 2,
}
const oil: CategorySummary = {
  id: 2,
  parentId: null,
  name: 'Nhớt',
  sortOrder: 2,
  isHidden: true,
  onSaleProductCount: 0,
}

const listPath = '/api/car-wash/categories'
const listCategories = () => jsonResponse(200, [carWash, motorbike, oil])

afterEach(() => {
  vi.unstubAllGlobals()
})

// M10 (F03, F04, F39, T32, T33)
describe('danh sách thư mục', () => {
  it('hiện thư mục cha, con ngay dưới, số sản phẩm đang bán và trạng thái ẩn', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories')

    const list = await screen.findByRole('list', { name: 'Danh sách thư mục' })
    const items = within(list).getAllByRole('listitem')
    expect(items.map((item) => item.querySelector('.category-name')?.textContent)).toEqual([
      'Rửa xe',
      'Xe máy',
      'Nhớt',
    ])
    expect(items[0]).toHaveTextContent('13 sản phẩm đang bán')
    expect(items[2]).toHaveTextContent('Đã ẩn')
    expect(screen.getByRole('link', { name: 'Việc với thư mục Xe máy' })).toHaveAttribute(
      'href',
      '/categories/11',
    )
    expect(screen.getByRole('link', { name: 'Thêm thư mục' })).toHaveAttribute(
      'href',
      '/categories/new',
    )
  })

  it('bấm tên thư mục mở danh sách sản phẩm lọc thư mục đó (M10)', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories')

    expect(await screen.findByRole('link', { name: 'Xe máy' })).toHaveAttribute(
      'href',
      '/products?category=11',
    )
  })

  it('mở từ đơn đang nhập thì có nút quay lại đơn (M10)', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories?returnTo=%2Forders%2Fnew')

    expect(await screen.findByRole('link', { name: /Đơn đang nhập/ })).toHaveAttribute(
      'href',
      '/orders/new',
    )
  })

  it('con của thư mục đã ẩn ghi "Ẩn theo thư mục cha" (T33)', async () => {
    fakeApi({
      [`GET ${listPath}`]: () => jsonResponse(200, [{ ...carWash, isHidden: true }, motorbike]),
    })
    renderApp('OWNER', '/categories')

    const child = (await screen.findByText('Xe máy')).closest('li')
    expect(child).toHaveTextContent('Ẩn theo thư mục cha')
  })

  it('thu ngân mở thì thấy không có quyền, không gọi API', async () => {
    const fetchMock = fakeApi({})
    renderApp('CASHIER', '/categories')

    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('thêm thư mục', () => {
  it('gửi tên và thư mục cha, xong về danh sách có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}`]: () => jsonResponse(201, { id: 30 }),
    })
    const router = renderApp('OWNER', '/categories/new')

    fireEvent.change(await screen.findByLabelText(/^Tên thư mục/), {
      target: { value: 'Xe tải' },
    })
    fireEvent.change(screen.getByLabelText('Thư mục cha'), { target: { value: '1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Thêm thư mục' }))

    expect(await screen.findByText('Đã thêm thư mục Xe tải.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories')
    expect(sentBody(fetchMock, 'POST', listPath)).toEqual({ name: 'Xe tải', parentId: 1 })
  })

  it('chỉ cho chọn thư mục cấp 1 làm thư mục cha (F39)', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/new')

    const parentSelect = await screen.findByLabelText('Thư mục cha')
    expect(
      within(parentSelect)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual(['Không có, là thư mục cấp 1', 'Rửa xe', 'Nhớt'])
  })

  it('tên trống thì báo dưới ô, không gửi', async () => {
    const fetchMock = fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Thêm thư mục' }))

    expect(await screen.findByText('Nhập tên thư mục')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', listPath)).toBeUndefined()
  })

  it('trùng tên thì báo dưới ô tên', async () => {
    fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}`]: () => problemResponse(409, 'CATEGORY_NAME_TAKEN'),
    })
    renderApp('OWNER', '/categories/new')

    const nameInput = await screen.findByLabelText(/^Tên thư mục/)
    fireEvent.change(nameInput, { target: { value: 'nhớt' } })
    fireEvent.click(screen.getByRole('button', { name: 'Thêm thư mục' }))

    expect(await screen.findByText('Đã có thư mục cùng tên ở đây')).toBeInTheDocument()
    expect(nameInput).toHaveAttribute('aria-invalid', 'true')
  })
})

describe('việc với một thư mục', () => {
  it('đứng đầu nhóm thì Lên trên mờ; Xuống dưới gửi yêu cầu và báo đã đưa xuống', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}/1/move-down`]: noContentResponse,
    })
    renderApp('OWNER', '/categories/1')

    expect(await screen.findByRole('button', { name: 'Lên trên' })).toBeDisabled()
    fireEvent.click(screen.getByRole('button', { name: 'Xuống dưới' }))

    expect(await screen.findByText('Đã đưa xuống dưới.')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(`${listPath}/1/move-down`, expect.anything())
  })

  it('ẩn thư mục đang hiện', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}/1/hide`]: noContentResponse,
    })
    renderApp('OWNER', '/categories/1')

    fireEvent.click(await screen.findByRole('button', { name: 'Ẩn thư mục' }))

    expect(await screen.findByText('Đã ẩn thư mục.')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(`${listPath}/1/hide`, expect.anything())
  })

  it('xoá hỏi lại trước; xoá xong về danh sách có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`DELETE ${listPath}/2`]: noContentResponse,
    })
    const router = renderApp('OWNER', '/categories/2')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá thư mục' }))
    const confirm = screen.getByRole('region', { name: 'Xác nhận xoá' })
    expect(fetchMock).not.toHaveBeenCalledWith(`${listPath}/2`, expect.anything())
    fireEvent.click(within(confirm).getByRole('button', { name: 'Xoá thư mục' }))

    expect(await screen.findByText('Đã xoá thư mục Nhớt.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories')
  })

  it('không xoá vì còn sản phẩm thì báo số sản phẩm theo M10', async () => {
    fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`DELETE ${listPath}/2`]: () =>
        jsonResponse(409, { status: 409, code: 'CATEGORY_HAS_PRODUCTS', productCount: 5 }),
    })
    renderApp('OWNER', '/categories/2')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá thư mục' }))
    fireEvent.click(
      within(screen.getByRole('region', { name: 'Xác nhận xoá' })).getByRole('button', {
        name: 'Xoá thư mục',
      }),
    )

    expect(
      await screen.findByText('Thư mục còn 5 sản phẩm. Hãy chuyển sản phẩm hoặc ẩn thư mục'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Xoá thư mục' })).toHaveFocus()
  })

  it('không tìm thấy thư mục thì báo, không vỡ trang', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/999')

    expect(
      await screen.findByText('Không tìm thấy thư mục này. Có thể máy khác vừa xoá.'),
    ).toBeInTheDocument()
  })
})

describe('chuyển thư mục cha', () => {
  it('chọn "Không có" thì gửi parentId trống, thành thư mục cấp 1', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`PUT ${listPath}/11/parent`]: noContentResponse,
    })
    const router = renderApp('OWNER', '/categories/11/move')

    fireEvent.change(await screen.findByLabelText('Thư mục cha'), { target: { value: '' } })
    fireEvent.click(screen.getByRole('button', { name: 'Chuyển thư mục' }))

    expect(await screen.findByText('Đã chuyển thư mục.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories/11')
    expect(sentBody(fetchMock, 'PUT', `${listPath}/11/parent`)).toEqual({ parentId: null })
  })

  // M10: thư mục đang có con không đặt làm con của thư mục khác
  it('thư mục đang có con thì giải thích, không có form', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/1/move')

    expect(await screen.findByText(/đang có thư mục con nên phải là thư mục/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Chuyển thư mục' })).not.toBeInTheDocument()
  })
})

describe('đổi tên', () => {
  it('gửi tên mới, xong về trang thư mục có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`PUT ${listPath}/2/name`]: noContentResponse,
    })
    renderApp('OWNER', '/categories/2/rename')

    const nameInput = await screen.findByLabelText(/^Tên thư mục/)
    expect(nameInput).toHaveValue('Nhớt')
    fireEvent.change(nameInput, { target: { value: 'Nhớt xe' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu tên mới' }))

    expect(await screen.findByText('Đã đổi tên thư mục.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${listPath}/2/name`)).toEqual({ name: 'Nhớt xe' })
  })
})
