import { render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createDraftOrder, type DraftOrder } from '../domain/draftOrder'
import { SavedOrderOfflineWarning } from './SavedOrderOfflineWarning'

const warning = 'Chỉ một máy thu tiền đơn này.'

function savedDraft(): DraftOrder {
  return {
    ...createDraftOrder(1, 'client-order-1'),
    saved: { orderId: 12, orderCode: 'DH000012', version: 1 },
  }
}

function setOnline(isOnline: boolean) {
  vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(isOnline)
}

afterEach(() => {
  vi.restoreAllMocks()
})

describe('SavedOrderOfflineWarning', () => {
  it('nhắc chỉ một máy thu tiền khi đơn lưu tạm mở lúc mất mạng', () => {
    setOnline(false)

    render(<SavedOrderOfflineWarning draft={savedDraft()} />)

    expect(screen.getByText(warning)).toBeInTheDocument()
  })

  it('không nhắc khi có mạng', () => {
    setOnline(true)

    render(<SavedOrderOfflineWarning draft={savedDraft()} />)

    expect(screen.queryByText(warning)).not.toBeInTheDocument()
  })

  it('không nhắc với đơn mới chưa lưu tạm', () => {
    setOnline(false)

    render(<SavedOrderOfflineWarning draft={createDraftOrder(1, 'client-order-2')} />)

    expect(screen.queryByText(warning)).not.toBeInTheDocument()
  })
})
