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
describe('danh sách danh mục', () => {
  it('hiện danh mục cha, con ngay dưới, số hàng hoá đang bán và trạng thái ẩn', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories')

    const list = await screen.findByRole('list', { name: 'Danh sách danh mục' })
    const items = within(list).getAllByRole('listitem')
    expect(items.map((item) => item.querySelector('.category-name')?.textContent)).toEqual([
      'Rửa xe',
      'Xe máy',
      'Nhớt',
    ])
    expect(items[0]).toHaveTextContent('13 hàng hoá đang bán')
    expect(items[2]).toHaveTextContent('Đã ẩn')
    expect(screen.getByRole('link', { name: 'Việc với danh mục Xe máy' })).toHaveAttribute(
      'href',
      '/categories/11',
    )
    expect(screen.getByRole('link', { name: 'Thêm danh mục' })).toHaveAttribute(
      'href',
      '/categories/new',
    )
  })

  it('chia trang 50 dòng trên điện thoại; con đầu trang ghi kèm tên cha', async () => {
    const children = Array.from({ length: 50 }, (_, index) => ({
      ...motorbike,
      id: 100 + index,
      name: `Con ${String(index + 1)}`,
      sortOrder: index + 1,
    }))
    fakeApi({ [`GET ${listPath}`]: () => jsonResponse(200, [carWash, ...children]) })
    renderApp('OWNER', '/categories?page=2')

    const list = await screen.findByRole('list', { name: 'Danh sách danh mục' })
    const items = within(list).getAllByRole('listitem')
    expect(items).toHaveLength(1)
    expect(items[0]?.querySelector('.category-name')).toHaveTextContent('Rửa xe › Con 50')
  })

  it('tìm danh mục theo tên không dấu; không khớp thì báo', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories')

    const search = await screen.findByRole('searchbox', { name: 'Tìm danh mục' })
    fireEvent.change(search, { target: { value: 'nhot' } })
    const items = within(screen.getByRole('list', { name: 'Danh sách danh mục' })).getAllByRole(
      'listitem',
    )
    expect(items.map((item) => item.querySelector('.category-name')?.textContent)).toEqual(['Nhớt'])

    fireEvent.change(search, { target: { value: 'abc' } })
    expect(screen.getByText('Không có danh mục nào khớp.')).toBeInTheDocument()
  })

  it('bấm tên danh mục mở danh sách hàng hoá lọc danh mục đó (M10)', async () => {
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

  it('con của danh mục đã ẩn ghi "Ẩn theo danh mục cha" (T33)', async () => {
    fakeApi({
      [`GET ${listPath}`]: () => jsonResponse(200, [{ ...carWash, isHidden: true }, motorbike]),
    })
    renderApp('OWNER', '/categories')

    const child = (await screen.findByText('Xe máy')).closest('li')
    expect(child).toHaveTextContent('Ẩn theo danh mục cha')
  })

  it('thu ngân mở thì thấy không có quyền, không gọi API', async () => {
    const fetchMock = fakeApi({})
    renderApp('CASHIER', '/categories')

    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(fetchMock).not.toHaveBeenCalled()
  })
})

describe('thêm danh mục', () => {
  it('gửi tên và danh mục cha, xong về danh sách có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}`]: () => jsonResponse(201, { id: 30 }),
    })
    const router = renderApp('OWNER', '/categories/new')

    fireEvent.change(await screen.findByLabelText(/^Tên danh mục/), {
      target: { value: 'Xe tải' },
    })
    fireEvent.change(screen.getByLabelText('Danh mục cha'), { target: { value: '1' } })
    fireEvent.click(screen.getByRole('button', { name: 'Thêm danh mục' }))

    expect(await screen.findByText('Đã thêm danh mục Xe tải.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories')
    expect(sentBody(fetchMock, 'POST', listPath)).toEqual({ name: 'Xe tải', parentId: 1 })
  })

  it('chỉ cho chọn danh mục cấp 1 làm danh mục cha (F39)', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/new')

    const parentSelect = await screen.findByLabelText('Danh mục cha')
    expect(
      within(parentSelect)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual(['Không có, là danh mục cấp 1', 'Rửa xe', 'Nhớt'])
  })

  it('tên trống thì báo dưới ô, không gửi', async () => {
    const fetchMock = fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/new')

    fireEvent.click(await screen.findByRole('button', { name: 'Thêm danh mục' }))

    expect(await screen.findByText('Nhập tên danh mục')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'POST', listPath)).toBeUndefined()
  })

  it('trùng tên thì báo dưới ô tên', async () => {
    fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}`]: () => problemResponse(409, 'CATEGORY_NAME_TAKEN'),
    })
    renderApp('OWNER', '/categories/new')

    const nameInput = await screen.findByLabelText(/^Tên danh mục/)
    fireEvent.change(nameInput, { target: { value: 'nhớt' } })
    fireEvent.click(screen.getByRole('button', { name: 'Thêm danh mục' }))

    expect(await screen.findByText('Đã có danh mục cùng tên ở đây')).toBeInTheDocument()
    expect(nameInput).toHaveAttribute('aria-invalid', 'true')
  })
})

describe('việc với một danh mục', () => {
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

  it('ẩn danh mục đang hiện', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`POST ${listPath}/1/hide`]: noContentResponse,
    })
    renderApp('OWNER', '/categories/1')

    fireEvent.click(await screen.findByRole('button', { name: 'Ẩn danh mục' }))

    expect(await screen.findByText('Đã ẩn danh mục.')).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledWith(`${listPath}/1/hide`, expect.anything())
  })

  it('xoá hỏi lại trước; xoá xong về danh sách có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`DELETE ${listPath}/2`]: noContentResponse,
    })
    const router = renderApp('OWNER', '/categories/2')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá danh mục' }))
    const confirm = screen.getByRole('region', { name: 'Xác nhận xoá' })
    expect(fetchMock).not.toHaveBeenCalledWith(`${listPath}/2`, expect.anything())
    fireEvent.click(within(confirm).getByRole('button', { name: 'Xoá danh mục' }))

    expect(await screen.findByText('Đã xoá danh mục Nhớt.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories')
  })

  it('không xoá vì còn hàng hoá thì báo số hàng hoá theo M10', async () => {
    fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`DELETE ${listPath}/2`]: () =>
        jsonResponse(409, { status: 409, code: 'CATEGORY_HAS_PRODUCTS', productCount: 5 }),
    })
    renderApp('OWNER', '/categories/2')

    fireEvent.click(await screen.findByRole('button', { name: 'Xoá danh mục' }))
    fireEvent.click(
      within(screen.getByRole('region', { name: 'Xác nhận xoá' })).getByRole('button', {
        name: 'Xoá danh mục',
      }),
    )

    expect(
      await screen.findByText('Danh mục còn 5 hàng hoá. Hãy chuyển hàng hoá hoặc ẩn danh mục'),
    ).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Xoá danh mục' })).toHaveFocus()
  })

  it('không tìm thấy danh mục thì báo, không vỡ trang', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/999')

    expect(
      await screen.findByText('Không tìm thấy danh mục này. Có thể máy khác vừa xoá.'),
    ).toBeInTheDocument()
  })
})

describe('chuyển danh mục cha', () => {
  it('chọn "Không có" thì gửi parentId trống, thành danh mục cấp 1', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`PUT ${listPath}/11/parent`]: noContentResponse,
    })
    const router = renderApp('OWNER', '/categories/11/move')

    fireEvent.change(await screen.findByLabelText('Danh mục cha'), { target: { value: '' } })
    fireEvent.click(screen.getByRole('button', { name: 'Chuyển danh mục' }))

    expect(await screen.findByText('Đã chuyển danh mục.')).toBeInTheDocument()
    expect(router.state.location.pathname).toBe('/categories/11')
    expect(sentBody(fetchMock, 'PUT', `${listPath}/11/parent`)).toEqual({ parentId: null })
  })

  // M10: danh mục đang có con không đặt làm con của danh mục khác
  it('danh mục đang có con thì giải thích, không có form', async () => {
    fakeApi({ [`GET ${listPath}`]: listCategories })
    renderApp('OWNER', '/categories/1/move')

    expect(await screen.findByText(/đang có danh mục con nên phải là danh mục/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Chuyển danh mục' })).not.toBeInTheDocument()
  })
})

describe('đổi tên', () => {
  it('gửi tên mới, xong về trang danh mục có câu báo', async () => {
    const fetchMock = fakeApi({
      [`GET ${listPath}`]: listCategories,
      [`PUT ${listPath}/2/name`]: noContentResponse,
    })
    renderApp('OWNER', '/categories/2/rename')

    const nameInput = await screen.findByLabelText(/^Tên danh mục/)
    expect(nameInput).toHaveValue('Nhớt')
    fireEvent.change(nameInput, { target: { value: 'Nhớt xe' } })
    fireEvent.click(screen.getByRole('button', { name: 'Lưu tên mới' }))

    expect(await screen.findByText('Đã đổi tên danh mục.')).toBeInTheDocument()
    expect(sentBody(fetchMock, 'PUT', `${listPath}/2/name`)).toEqual({ name: 'Nhớt xe' })
  })
})
