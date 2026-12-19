import { QueryClientProvider } from '@tanstack/react-query'
import { useCallback, useEffect, useMemo, useState } from 'react'
import { createBrowserRouter, RouterProvider, type DataRouter } from 'react-router'
import { authApi, type CurrentUser } from '../features/auth/authApi'
import { LoginPage } from '../features/auth/LoginPage'
import { settingsApi } from '../features/settings/settingsApi'
import { signedInUserCopy } from '../features/auth/signedInUserCopy'
import { SessionContext, type Session } from '../features/auth/session'
import { ApiError } from '../shared/api/ApiError'
import { isResultUncertain } from '../shared/api/sendUntilKnown'
import { sessionExpiredMessage } from '../shared/api/errorMessages'
import { createQueryClient } from '../shared/api/queryClient'
import { onSessionExpired } from '../shared/api/sessionExpiry'
import { homePath } from '../shared/homePath'
import type { ScreenState } from '../shared/screen-state/ScreenState'
import { ScreenStateView } from '../shared/screen-state/ScreenStateView'
import { createRoutesFor } from './routes'

const passwordChangedNotice = 'Đã đổi mật khẩu. Đăng nhập lại bằng mật khẩu mới.'

type AuthState =
  | { readonly kind: 'checking' }
  | { readonly kind: 'checkFailed'; readonly error: unknown }
  | { readonly kind: 'signedOut'; readonly notice?: string }
  | { readonly kind: 'signedIn'; readonly user: CurrentUser }

/** Mở app thì hỏi máy chủ phiên còn không; chưa đăng nhập thì hiện M01, đã đăng nhập thì vào app theo vai trò. */
export function App() {
  const [authState, setAuthState] = useState<AuthState>({ kind: 'checking' })
  const [checkAttempt, setCheckAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    authApi
      .getCurrentUser(controller.signal)
      .then((user) => {
        setAuthState({ kind: 'signedIn', user })
      })
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return
        }
        if (error instanceof ApiError && error.isUnauthenticated) {
          setAuthState({ kind: 'signedOut' })
          return
        }
        if (!isResultUncertain(error)) {
          setAuthState({ kind: 'checkFailed', error })
          return
        }
        // Không tới được máy chủ: vào app bằng người đăng nhập lần trước để bán khi mất mạng (mục 4.10)
        // Không đọc được bộ nhớ máy thì coi như chưa có bản sao: báo lỗi kèm nút Thử lại
        void signedInUserCopy
          .load()
          .catch(() => null)
          .then((user) => {
            if (!controller.signal.aborted) {
              setAuthState(
                user === null ? { kind: 'checkFailed', error } : { kind: 'signedIn', user },
              )
            }
          })
      })
    return () => {
      controller.abort()
    }
  }, [checkAttempt])

  useEffect(() => {
    if (authState.kind === 'signedIn') {
      void signedInUserCopy.save(authState.user)
    }
    if (authState.kind === 'signedOut') {
      void signedInUserCopy.remove()
    }
  }, [authState])

  // Phiên hết hoặc bị khoá giữa chừng (401 ở bất kỳ API nào): về M01, không phải đăng xuất (mục 3.3)
  useEffect(
    () =>
      onSessionExpired(() => {
        setAuthState((current) =>
          current.kind === 'signedIn'
            ? { kind: 'signedOut', notice: sessionExpiredMessage }
            : current,
        )
      }),
    [],
  )

  const logIn = useCallback((user: CurrentUser) => {
    // M01: đăng nhập xong vào Tổng quan (M02)
    window.history.replaceState(null, '', homePath)
    setAuthState({ kind: 'signedIn', user })
  }, [])

  const endAfterPasswordChange = useCallback(() => {
    setAuthState({ kind: 'signedOut', notice: passwordChangedNotice })
  }, [])

  const refreshUser = useCallback(async () => {
    const user = await authApi.getCurrentUser()
    setAuthState((current) => (current.kind === 'signedIn' ? { kind: 'signedIn', user } : current))
  }, [])

  switch (authState.kind) {
    case 'checking':
    case 'checkFailed':
      return (
        <main className="app-content">
          <ScreenStateView
            state={toScreenState(authState)}
            emptyMessage=""
            onRetry={() => {
              setAuthState({ kind: 'checking' })
              setCheckAttempt((current) => current + 1)
            }}
          >
            {() => null}
          </ScreenStateView>
        </main>
      )
    case 'signedOut':
      return <LoginScreen notice={authState.notice} onLoggedIn={logIn} />
    case 'signedIn':
      return (
        <SignedInApp
          user={authState.user}
          endAfterPasswordChange={endAfterPasswordChange}
          refreshUser={refreshUser}
        />
      )
  }
}

function toScreenState(
  authState: Extract<AuthState, { kind: 'checking' | 'checkFailed' }>,
): ScreenState<never> {
  return authState.kind === 'checking'
    ? { kind: 'loading' }
    : { kind: 'error', error: authState.error }
}

/** M01 kèm tên tiệm (M01). Không lấy được tên thì vẫn đăng nhập được, chỉ hiện tên app. */
function LoginScreen({
  notice,
  onLoggedIn,
}: {
  notice?: string
  onLoggedIn: (user: CurrentUser) => void
}) {
  const [shopName, setShopName] = useState<string | null>(null)

  useEffect(() => {
    const controller = new AbortController()
    settingsApi
      .getShopName(controller.signal)
      .then(setShopName)
      // Tên tiệm chỉ để nhận ra đúng app; lỗi thì giữ tên app, không chặn đăng nhập
      .catch(() => undefined)
    return () => {
      controller.abort()
    }
  }, [])

  return <LoginPage shopName={shopName ?? undefined} notice={notice} onLoggedIn={onLoggedIn} />
}

function SignedInApp({
  user,
  endAfterPasswordChange,
  refreshUser,
}: {
  user: CurrentUser
  endAfterPasswordChange: () => void
  refreshUser: () => Promise<void>
}) {
  // Mỗi lần đăng nhập dựng router mới theo vai trò; đóng router cũ để không còn nghe lịch sử trình duyệt
  const [router, setRouter] = useState<DataRouter | null>(null)
  useEffect(() => {
    const created = createBrowserRouter(createRoutesFor(user.role))
    // Router là tài nguyên bên ngoài phải đóng khi thôi dùng: tạo trong render thì StrictMode chạy effect hai lần
    // sẽ đóng mất router đang dùng, nên tạo và đóng cùng trong effect
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setRouter(created)
    return () => {
      created.dispose()
    }
  }, [user.role])

  // Dữ liệu máy chủ của người này chỉ nằm trong bộ nhớ; đăng nhập người khác thì tạo mới (mục 8 thiết kế source base)
  const [queryClient] = useState(createQueryClient)

  const session = useMemo<Session>(
    () => ({ user, endAfterPasswordChange, refreshUser }),
    [user, endAfterPasswordChange, refreshUser],
  )

  if (router === null) {
    return null
  }

  return (
    <QueryClientProvider client={queryClient}>
      <SessionContext value={session}>
        <RouterProvider router={router} />
      </SessionContext>
    </QueryClientProvider>
  )
}
