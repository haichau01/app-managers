import { fireEvent, screen, waitFor, within } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, noContentResponse, problemResponse } from '../../test/fakeApi'
import { renderApp } from '../../test/renderApp'

const compareKey = 'POST /api/backups/compare'
const importKey = 'POST /api/backups/import'
const shopName = 'Tiệm rửa xe Lan'
const importId = '3f2504e0-4f89-41d3-9a0c-0305e82c3301'
const statusKey = `GET /api/backups/imports/${importId}`

const noGroup = {
  added: 0,
  updated: 0,
  onlyInSystem: 0,
  onlyInFile: 0,
  systemCodes: [],
  fileCodes: [],
}
const emptyModule = {
  unusableReason: null,
  systemDataUntil: '2026-12-10T11:20:00Z',
  groups: [],
  addedAccounts: [],
  changedAccounts: [],
  mismatchedUsernames: [],
}
const newerCarWash = {
  ...emptyModule,
  module: 'car-wash',
  outcome: 'FILE_NEWER',
  groups: [
    { ...noGroup, name: 'orders', added: 100, updated: 6, onlyInFile: 106 },
    { ...noGroup, name: 'vouchers' },
  ],
  addedAccounts: ['Trần Văn Hùng'],
}
const newerRental = { ...emptyModule, module: 'rental', outcome: 'FILE_NEWER' }
const divergedRental = {
  ...emptyModule,
  module: 'rental',
  outcome: 'DIVERGED',
  groups: [
    {
      ...noGroup,
      name: 'vouchers',
      onlyInSystem: 1,
      onlyInFile: 14,
      systemCodes: ['KA-PT00032'],
      fileCodes: ['KA-PT00031'],
    },
  ],
}

function comparisonOf(...modules: object[]) {
  return () => jsonResponse(200, { shopName, fileCreatedAt: '2026-12-17T14:30:00Z', modules })
}

async function checkFile() {
  fireEvent.change(await screen.findByLabelText(/^File sao lưu/), {
    target: { files: [new File(['x'], 'ca-hai-2026-12-17.gpg')] },
  })
  fireEvent.change(screen.getByLabelText(/^Mật khẩu file/), { target: { value: 'mat khau file' } })
  fireEvent.change(screen.getByLabelText(/^Mật khẩu đăng nhập/), { target: { value: 'dang-nhap' } })
  fireEvent.click(screen.getByRole('button', { name: 'Kiểm tra file' }))
}

async function confirmImport(buttonName: RegExp, typedName = shopName) {
  fireEvent.click(await screen.findByRole('button', { name: buttonName }))
  const sheet = within(await screen.findByRole('dialog'))
  fireEvent.change(sheet.getByLabelText(/^Gõ tên tiệm/), { target: { value: typedName } })
  fireEvent.click(sheet.getByRole('button', { name: buttonName }))
  return sheet
}

/** Phần JSON đi trước file trong yêu cầu. */
async function sentRequest(fetchMock: ReturnType<typeof fakeApi>, path: string): Promise<unknown> {
  const body = fetchMock.mock.calls.find(([input]) => input === path)?.[1]?.body
  if (!(body instanceof FormData)) {
    throw new Error(`Chưa gửi file tới ${path}`)
  }
  expect([...body.keys()]).toEqual(['request', 'file'])
  const request = body.get('request')
  if (!(request instanceof Blob)) {
    throw new Error('Thiếu phần JSON')
  }
  return JSON.parse(await readText(request)) as unknown
}

// Blob của jsdom không có text()
function readText(blob: Blob): Promise<string> {
  return new Promise((resolve) => {
    const reader = new FileReader()
    reader.onload = () => {
      resolve(reader.result as string)
    }
    reader.readAsText(blob)
  })
}

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
  vi.useRealTimers()
})

// M26, F51
describe('nạp từ file', () => {
  it('hiện kết quả từng phần; phần rẽ nhánh bị khoá kèm mã để đối chiếu', async () => {
    const fetchMock = fakeApi({ [compareKey]: comparisonOf(newerCarWash, divergedRental) })
    renderApp('SUPER_ADMIN', '/backup/import')
    await checkFile()

    const carWash = within(await screen.findByRole('region', { name: 'Kết quả phần rửa xe' }))
    expect(carWash.getByRole('checkbox')).toBeChecked()
    expect(carWash.getByText('thêm 100, cập nhật 6')).toBeInTheDocument()
    expect(carWash.getByText('Trần Văn Hùng')).toBeInTheDocument()
    const rental = within(screen.getByRole('region', { name: 'Kết quả phần nhà trọ' }))
    expect(rental.getByRole('checkbox')).toBeDisabled()
    expect(rental.getByText('Phiếu quỹ: 1')).toBeInTheDocument()
    expect(rental.getByText(/KA-PT00032/)).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Nạp dữ liệu rửa xe' })).toBeInTheDocument()
    expect(await sentRequest(fetchMock, '/api/backups/compare')).toEqual({
      filePassword: 'mat khau file',
      currentPassword: 'dang-nhap',
    })
  })

  it('không phần nào nạp được thì không có nút nạp', async () => {
    fakeApi({ [compareKey]: comparisonOf({ ...newerRental, outcome: 'UP_TO_DATE' }) })
    renderApp('SUPER_ADMIN', '/backup/import')
    await checkFile()

    expect(await screen.findByText(/^Hệ thống đã có đủ dữ liệu/)).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: /^Nạp dữ liệu/ })).not.toBeInTheDocument()
  })

  it('gõ sai tên tiệm thì không gửi; gõ đúng thì nạp rồi mời đăng nhập lại', async () => {
    const fetchMock = fakeApi({
      [compareKey]: comparisonOf(newerCarWash, newerRental),
      [importKey]: noContentResponse,
    })
    const endSession = vi.fn<(notice: string) => void>()
    renderApp('SUPER_ADMIN', '/backup/import', undefined, endSession)
    await checkFile()

    const sheet = await confirmImport(/^Nạp dữ liệu cả hai phần/, 'Tiệm khác')
    expect(sheet.getByText('Tên tiệm gõ lại chưa đúng')).toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContain('/api/backups/import')

    fireEvent.change(sheet.getByLabelText(/^Gõ tên tiệm/), { target: { value: shopName } })
    fireEvent.click(sheet.getByRole('button', { name: /^Nạp dữ liệu/ }))

    await waitFor(() => {
      expect(endSession).toHaveBeenCalledWith(
        expect.stringMatching(/^Đã nạp xong cả hai phần\. .*Mời đăng nhập lại/),
      )
    })
    expect(await sentRequest(fetchMock, '/api/backups/import')).toMatchObject({
      modules: ['car-wash', 'rental'],
      shopName,
    })
  })

  it('chỉ nạp nhà trọ thì ở lại trang, không phải đăng nhập lại', async () => {
    fakeApi({ [compareKey]: comparisonOf(newerRental), [importKey]: noContentResponse })
    const endSession = vi.fn<(notice: string) => void>()
    renderApp('SUPER_ADMIN', '/backup/import', undefined, endSession)
    await checkFile()
    await confirmImport(/^Nạp dữ liệu nhà trọ/)

    expect(await screen.findByText(/^Đã nạp xong nhà trọ/)).toBeInTheDocument()
    expect(endSession).not.toHaveBeenCalled()
  })

  it.each([
    ['SUCCEEDED', /^Đã nạp xong nhà trọ/],
    ['NOT_IMPORTED', /^Chưa nạp được\. Dữ liệu giữ nguyên/],
  ])(
    'mất kết nối khi đang nạp thì hỏi lại kết quả (%s), không gửi file lần nữa',
    async (status, text) => {
      vi.spyOn(crypto, 'randomUUID').mockReturnValue(importId)
      let importCount = 0
      let askCount = 0
      fakeApi({
        [compareKey]: comparisonOf(newerRental),
        [importKey]: () => {
          importCount++
          return Promise.reject(new TypeError('network error'))
        },
        [statusKey]: () => {
          askCount++
          return askCount === 1
            ? Promise.reject(new TypeError('network error'))
            : jsonResponse(200, { status })
        },
      })
      renderApp('SUPER_ADMIN', '/backup/import')
      await checkFile()
      const sheet = await confirmImport(/^Nạp dữ liệu nhà trọ/)

      expect(await sheet.findByText(/Đang kiểm tra kết quả/)).toBeInTheDocument()
      expect(await screen.findByText(text, undefined, { timeout: 5_000 })).toBeInTheDocument()
      expect([importCount, askCount]).toEqual([1, 2])
    },
    10_000,
  )

  it('thiếu ô thì báo dưới ô; sai mật khẩu file thì báo dưới ô đó', async () => {
    const fetchMock = fakeApi({
      [compareKey]: () => problemResponse(400, 'BACKUP_FILE_UNREADABLE'),
    })
    renderApp('SUPER_ADMIN', '/backup/import')
    fireEvent.click(await screen.findByRole('button', { name: 'Kiểm tra file' }))
    expect(screen.getByText('Chọn file sao lưu')).toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContain('/api/backups/compare')

    await checkFile()
    expect(await screen.findByText(/^Sai mật khẩu file, hoặc file hỏng/)).toBeInTheDocument()
    expect(screen.getByLabelText(/^Mật khẩu file/)).toHaveFocus()
  })

  it('chủ tiệm không mở được trang này', async () => {
    fakeApi({})
    renderApp('OWNER', '/backup/import')
    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
  })
})
