import { QueryClientProvider } from '@tanstack/react-query'
import { render } from '@testing-library/react'
import { createMemoryRouter, RouterProvider } from 'react-router'
import { createRoutesFor } from '../app/routes'
import { SessionContext } from '../features/auth/session'
import type { UserRole } from '../features/auth/userRole'
import { createQueryClient } from '../shared/api/queryClient'

/** Người đang đăng nhập trong test: id 1, như phiên máy chủ trả. */
export const signedInUserId = 1

/**
 * Mở app đã đăng nhập ở một đường dẫn, đủ router, dữ liệu máy chủ và phiên như khi chạy thật.
 * @param refreshUser Thay việc đọc lại người đăng nhập, để test kiểm tra app có gọi không. */
export function renderApp(
  role: UserRole,
  path: string,
  refreshUser: () => Promise<void> = () => Promise.resolve(),
  endSession: (notice: string) => void = () => undefined,
) {
  const router = createMemoryRouter(createRoutesFor(role), { initialEntries: [path] })
  const session = {
    user: { userId: signedInUserId, firstName: 'Lan', fullName: 'Nguyễn Thị Lan', role },
    endSession,
    refreshUser,
  }
  render(
    <QueryClientProvider client={createQueryClient()}>
      <SessionContext value={session}>
        <RouterProvider router={router} />
      </SessionContext>
    </QueryClientProvider>,
  )
  return router
}
