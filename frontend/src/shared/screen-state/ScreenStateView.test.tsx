import { act, fireEvent, render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { ApiError } from '../api/ApiError'
import type { ScreenState } from './ScreenState'
import { ScreenStateView, slowLoadingMilliseconds } from './ScreenStateView'

function renderState(state: ScreenState<string>, onRetry = vi.fn<() => void>()) {
  render(
    <MemoryRouter>
      <ScreenStateView state={state} emptyMessage="Hôm nay chưa có hoá đơn" onRetry={onRetry}>
        {(data) => <p>Dữ liệu: {data}</p>}
      </ScreenStateView>
    </MemoryRouter>,
  )
  return onRetry
}

afterEach(() => {
  vi.useRealTimers()
})

describe('ScreenStateView', () => {
  it('hiện dữ liệu khi đã tải xong', () => {
    renderState({ kind: 'ready', data: '3 hoá đơn' })

    expect(screen.getByText('Dữ liệu: 3 hoá đơn')).toBeInTheDocument()
  })

  it('dữ liệu cũ do tải lại lỗi thì ghi giờ cập nhật', () => {
    // 07:05 UTC là 14:05 giờ Việt Nam
    renderState({ kind: 'ready', data: '3 hoá đơn', staleSince: '2026-12-07T07:05:00Z' })

    expect(screen.getByText('Dữ liệu: 3 hoá đơn')).toBeInTheDocument()
    expect(screen.getByText(/Cập nhật lúc 14:05/)).toBeInTheDocument()
  })

  it('hiện câu giải thích khi trống', () => {
    renderState({ kind: 'empty' })

    expect(screen.getByText('Hôm nay chưa có hoá đơn')).toBeInTheDocument()
  })

  it('chỉ hiện nút Thử lại khi tải quá 10 giây', () => {
    vi.useFakeTimers()
    const onRetry = renderState({ kind: 'loading' })
    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument()

    act(() => {
      vi.advanceTimersByTime(slowLoadingMilliseconds)
    })
    fireEvent.click(screen.getByRole('button', { name: 'Thử lại' }))

    expect(onRetry).toHaveBeenCalledOnce()
  })

  it('bấm Thử lại khi vẫn đang tải thì chờ thêm 10 giây mới hiện lại nút', () => {
    vi.useFakeTimers()
    renderState({ kind: 'loading' })
    act(() => {
      vi.advanceTimersByTime(slowLoadingMilliseconds)
    })

    fireEvent.click(screen.getByRole('button', { name: 'Thử lại' }))

    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument()
    act(() => {
      vi.advanceTimersByTime(slowLoadingMilliseconds)
    })
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })

  it('hiện câu lỗi máy chủ và nút Thử lại', () => {
    renderState({ kind: 'error', error: new ApiError(500, 'INTERNAL_ERROR') })

    expect(screen.getByRole('alert')).toHaveTextContent('Chưa thực hiện được. Vui lòng thử lại.')
    expect(screen.getByRole('button', { name: 'Thử lại' })).toBeInTheDocument()
  })

  it('coi lỗi không tới được máy chủ là mất mạng', () => {
    renderState({ kind: 'error', error: new ApiError(null, 'NETWORK_UNAVAILABLE') })

    expect(
      screen.getByText('Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'),
    ).toBeInTheDocument()
    expect(screen.queryByRole('alert')).not.toBeInTheDocument()
  })

  it('hiện mất mạng', () => {
    renderState({ kind: 'offline' })

    expect(
      screen.getByText('Không kết nối được máy chủ. Kiểm tra mạng rồi thử lại.'),
    ).toBeInTheDocument()
  })

  it('báo không có quyền và cho về Tổng quan', () => {
    renderState({ kind: 'forbidden' })

    expect(screen.getByText('Bạn không có quyền xem mục này')).toBeInTheDocument()
    expect(screen.getByRole('link', { name: 'Về Tổng quan' })).toHaveAttribute('href', '/')
  })

  it('máy chủ trả 403 FORBIDDEN thì báo không có quyền, không phải lỗi', () => {
    renderState({ kind: 'error', error: new ApiError(403, 'FORBIDDEN') })

    expect(screen.getByText('Bạn không có quyền xem mục này')).toBeInTheDocument()
    expect(screen.queryByRole('button', { name: 'Thử lại' })).not.toBeInTheDocument()
  })

  it('403 có mã khác FORBIDDEN vẫn là lỗi có câu riêng', () => {
    renderState({ kind: 'error', error: new ApiError(403, 'USER_LOCKED') })

    expect(screen.getByRole('alert')).toHaveTextContent('Tài khoản đã bị khoá')
  })
})
