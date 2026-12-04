import { act, render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { OfflineBanner } from './OfflineBanner'

function setOnline(isOnline: boolean) {
  vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(isOnline)
  window.dispatchEvent(new Event(isOnline ? 'online' : 'offline'))
}

afterEach(() => {
  vi.restoreAllMocks()
})

describe('OfflineBanner', () => {
  it('ẩn khi có mạng', () => {
    setOnline(true)

    render(<OfflineBanner />)

    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })

  it('hiện khi mất mạng và ẩn khi có mạng lại', () => {
    setOnline(true)
    render(<OfflineBanner />)

    act(() => {
      setOnline(false)
    })
    expect(screen.getByRole('status')).toHaveTextContent('Đang ngoại tuyến')

    act(() => {
      setOnline(true)
    })
    expect(screen.queryByRole('status')).not.toBeInTheDocument()
  })
})
