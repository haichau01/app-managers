import { fireEvent, screen, waitFor } from '@testing-library/react'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { fakeApi, jsonResponse, problemResponse, sentBody } from '../../test/fakeApi'
import { renderApp } from '../../test/renderApp'
import { menuReminderOf, reminderOf } from './backupReminder'

const lastDownloadsKey = 'GET /api/backups/last-downloads'
const downloadPath = '/api/backups/download'
const filePassword = 'mat khau file dai'

function daysAgo(days: number): string {
  return new Date(Date.now() - days * 86_400_000).toISOString()
}

const recentDownloads = [
  { module: 'car-wash', downloadedAt: daysAgo(1), downloadedBy: 'Phạm Quốc Bảo' },
  { module: 'rental', downloadedAt: daysAgo(10), downloadedBy: 'Phạm Quốc Bảo' },
]

function fileResponse(): Response {
  return new Response('file', {
    headers: { 'Content-Disposition': 'attachment; filename=ca-hai-2026-12-19.gpg' },
  })
}

function fillPasswords(current: string, file: string, confirm = file) {
  fireEvent.change(screen.getByLabelText(/^Mật khẩu đăng nhập/), { target: { value: current } })
  fireEvent.change(screen.getByLabelText(/^Đặt mật khẩu cho file/), { target: { value: file } })
  fireEvent.change(screen.getByLabelText(/^Gõ lại mật khẩu file/), { target: { value: confirm } })
}

function submit() {
  fireEvent.click(screen.getByRole('button', { name: 'Tải bản sao lưu' }))
}

let clickLink: ReturnType<typeof vi.spyOn>

beforeEach(() => {
  vi.stubGlobal(
    'URL',
    Object.assign(URL, { createObjectURL: vi.fn(() => 'blob:x'), revokeObjectURL: vi.fn() }),
  )
  // jsdom không tải file thật được
  clickLink = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => undefined)
})

afterEach(() => {
  vi.unstubAllGlobals()
  vi.restoreAllMocks()
})

// M26, F50
describe('sao lưu dữ liệu', () => {
  it('chọn sẵn cả hai phần; tải xong thì lưu file và xoá mật khẩu đã gõ', async () => {
    const fetchMock = fakeApi({
      [lastDownloadsKey]: () => jsonResponse(200, recentDownloads),
      [`POST ${downloadPath}`]: fileResponse,
    })
    renderApp('SUPER_ADMIN', '/backup')

    expect(await screen.findByRole('radio', { name: /^Cả hai/ })).toBeChecked()
    expect(screen.getByText('10 ngày chưa tải.', { exact: false })).toHaveTextContent('Nhà trọ:')
    fillPasswords('mat-khau-dung', filePassword)
    submit()

    expect(await screen.findByText(/^Đã tải xong/)).toBeInTheDocument()
    expect(clickLink).toHaveBeenCalledOnce()
    expect(sentBody(fetchMock, 'POST', downloadPath)).toEqual({
      modules: ['car-wash', 'rental'],
      currentPassword: 'mat-khau-dung',
      filePassword,
    })
    expect(screen.getByLabelText(/^Mật khẩu đăng nhập/)).toHaveValue('')
    expect(screen.getByLabelText(/^Đặt mật khẩu cho file/)).toHaveValue('')
  })

  it('chọn một phần thì chỉ gửi phần đó, và không nhắc ảnh CCCD khi chỉ có rửa xe', async () => {
    const fetchMock = fakeApi({
      [lastDownloadsKey]: () => jsonResponse(200, recentDownloads),
      [`POST ${downloadPath}`]: fileResponse,
    })
    renderApp('SUPER_ADMIN', '/backup')

    fireEvent.click(await screen.findByRole('radio', { name: /^Rửa xe/ }))
    expect(screen.queryByText(/ảnh CCCD/)).not.toBeInTheDocument()
    fillPasswords('mat-khau-dung', filePassword)
    submit()

    await waitFor(() => {
      expect(sentBody(fetchMock, 'POST', downloadPath)).toMatchObject({ modules: ['car-wash'] })
    })
  })

  it('mật khẩu file ngắn hoặc gõ lại khác thì báo dưới ô, không gọi máy chủ', async () => {
    const fetchMock = fakeApi({ [lastDownloadsKey]: () => jsonResponse(200, recentDownloads) })
    renderApp('SUPER_ADMIN', '/backup')
    await screen.findByRole('radio', { name: /^Cả hai/ })

    fillPasswords('mat-khau-dung', 'ngan', 'khac')
    submit()

    expect(screen.getByText('Mật khẩu file phải có ít nhất 12 ký tự')).toBeInTheDocument()
    expect(screen.getByText('Hai lần nhập mật khẩu file chưa giống nhau')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Đặt mật khẩu cho file/)).toHaveFocus()
    expect(sentBody(fetchMock, 'POST', downloadPath)).toBeUndefined()
  })

  it('sai mật khẩu đăng nhập thì báo dưới ô đó', async () => {
    fakeApi({
      [lastDownloadsKey]: () => jsonResponse(200, recentDownloads),
      [`POST ${downloadPath}`]: () => problemResponse(400, 'CURRENT_PASSWORD_WRONG'),
    })
    renderApp('SUPER_ADMIN', '/backup')
    await screen.findByRole('radio', { name: /^Cả hai/ })

    fillPasswords('sai', filePassword)
    submit()

    expect(await screen.findByText('Mật khẩu đăng nhập không đúng')).toBeInTheDocument()
    expect(screen.getByLabelText(/^Mật khẩu đăng nhập/)).toHaveFocus()
    expect(clickLink).not.toHaveBeenCalled()
  })

  it('đứt giữa lúc tải thì báo lỗi, không lưu file thiếu', async () => {
    fakeApi({
      [lastDownloadsKey]: () => jsonResponse(200, recentDownloads),
      [`POST ${downloadPath}`]: () =>
        new Response(
          new ReadableStream({
            start(controller) {
              controller.enqueue(new Uint8Array([1, 2, 3]))
              controller.error(new TypeError('network error'))
            },
          }),
        ),
    })
    renderApp('SUPER_ADMIN', '/backup')
    await screen.findByRole('radio', { name: /^Cả hai/ })

    fillPasswords('mat-khau-dung', filePassword)
    submit()

    expect(await screen.findByText(/^Không kết nối được máy chủ/)).toBeInTheDocument()
    expect(clickLink).not.toHaveBeenCalled()
    expect(screen.getByRole('button', { name: 'Tải bản sao lưu' })).toBeEnabled()
  })

  it('chưa tải lần nào thì nói rõ', async () => {
    fakeApi({
      [lastDownloadsKey]: () =>
        jsonResponse(
          200,
          recentDownloads.map((last) => ({ ...last, downloadedAt: null, downloadedBy: null })),
        ),
    })
    renderApp('SUPER_ADMIN', '/backup')

    expect(await screen.findByText('Chưa có bản sao lưu nào được tải về.')).toBeInTheDocument()
  })

  it('trang Thêm của cấp cao nhất có mục này kèm câu nhắc; chủ tiệm không có và không mở được', async () => {
    const fetchMock = fakeApi({ [lastDownloadsKey]: () => jsonResponse(200, recentDownloads) })
    renderApp('SUPER_ADMIN', '/more')
    const links = await screen.findAllByRole('link', {
      name: /^Sao lưu dữ liệu\s*Nhà trọ: 10 ngày chưa tải/,
    })
    expect(links[0]).toHaveAttribute('href', '/backup')

    document.body.innerHTML = ''
    fetchMock.mockClear()
    renderApp('OWNER', '/backup')
    expect(await screen.findByRole('heading', { name: 'Không có quyền' })).toBeInTheDocument()
    expect(screen.queryByRole('link', { name: /Sao lưu dữ liệu/ })).not.toBeInTheDocument()
    expect(fetchMock.mock.calls.map(([input]) => input)).not.toContain(
      '/api/backups/last-downloads',
    )
  })
})

describe('câu nhắc', () => {
  const now = new Date('2026-12-19T05:00:00Z')
  const downloadedAt = (at: string | null) =>
    ({ module: 'rental', downloadedAt: at, downloadedBy: null }) as const

  it('chỉ nhắc khi đã quá 7 ngày, đếm theo ngày Việt Nam', () => {
    // 23:30 ngày 12/12 giờ Việt Nam: mới 7 ngày
    expect(reminderOf(downloadedAt('2026-12-12T16:30:00Z'), now)).toBeNull()
    // 23:30 ngày 11/12 giờ Việt Nam: 8 ngày
    expect(reminderOf(downloadedAt('2026-12-11T16:30:00Z'), now)).toBe('8 ngày chưa tải')
    expect(reminderOf(downloadedAt(null), now)).toBe('chưa tải lần nào')
  })

  it('không có gì để nhắc thì menu không có dòng phụ', () => {
    expect(menuReminderOf([downloadedAt('2026-12-18T05:00:00Z')], now)).toBeUndefined()
  })
})
