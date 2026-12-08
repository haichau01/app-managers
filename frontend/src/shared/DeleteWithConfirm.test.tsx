import { QueryClientProvider } from '@tanstack/react-query'
import { render, screen } from '@testing-library/react'
import { afterEach, describe, expect, it, vi } from 'vitest'
import { createQueryClient } from './api/queryClient'
import { DeleteWithConfirm } from './DeleteWithConfirm'

afterEach(() => {
  vi.restoreAllMocks()
})

describe('DeleteWithConfirm', () => {
  it('làm mờ nút Xoá và báo lý do khi mất mạng', () => {
    vi.spyOn(navigator, 'onLine', 'get').mockReturnValue(false)

    render(
      <QueryClientProvider client={createQueryClient()}>
        <DeleteWithConfirm
          buttonLabel="Xoá danh mục"
          question="Xoá danh mục này?"
          remove={() => Promise.resolve()}
          errorMessageOf={() => ''}
          onAsk={() => undefined}
          onDeleted={() => Promise.resolve()}
        />
      </QueryClientProvider>,
    )

    expect(screen.getByRole('button', { name: 'Xoá danh mục' })).toBeDisabled()
    expect(screen.getByText(/Mất mạng: chưa lưu được/)).toBeInTheDocument()
  })
})
