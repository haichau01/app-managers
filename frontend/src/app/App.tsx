import { useCallback, useEffect, useMemo, useState } from 'react'
import { createBrowserRouter, RouterProvider, type DataRouter } from 'react-router'
import { authApi, type CurrentUser } from '../features/auth/authApi'
import { LoginPage } from '../features/auth/LoginPage'
import { SessionContext, type Session } from '../features/auth/session'
import { ApiError } from '../shared/api/ApiError'
import { onSessionExpired } from '../shared/api/sessionExpiry'
import { homePath } from '../shared/homePath'
import type { ScreenState } from '../shared/screen-state/ScreenState'
import { ScreenStateView } from '../shared/screen-state/ScreenStateView'
import { createAppRoutes } from './routes'

const sessionExpiredNotice = 'Phiên đăng nhập đã hết. Vui lòng đăng nhập lại.'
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
        setAuthState({ kind: 'checkFailed', error })
      })
    return () => {
      controller.abort()
    }
  }, [checkAttempt])

  // Phiên hết hoặc bị khoá giữa chừng (401 ở bất kỳ API nào): về M01, không phải đăng xuất (mục 3.3)
  useEffect(
    () =>
      onSessionExpired(() => {
        setAuthState((current) =>
          current.kind === 'signedIn'
            ? { kind: 'signedOut', notice: sessionExpiredNotice }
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
      return <LoginPage notice={authState.notice} onLoggedIn={logIn} />
    case 'signedIn':
      return <SignedInApp user={authState.user} endAfterPasswordChange={endAfterPasswordChange} />
  }
}

function toScreenState(
  authState: Extract<AuthState, { kind: 'checking' | 'checkFailed' }>,
): ScreenState<never> {
  return authState.kind === 'checking'
    ? { kind: 'loading' }
    : { kind: 'error', error: authState.error }
}

function SignedInApp({
  user,
  endAfterPasswordChange,
}: {
  user: CurrentUser
  endAfterPasswordChange: () => void
}) {
  // Mỗi lần đăng nhập dựng router mới theo vai trò; đóng router cũ để không còn nghe lịch sử trình duyệt
  const [router, setRouter] = useState<DataRouter | null>(null)
  useEffect(() => {
    const created = createBrowserRouter(createAppRoutes(user.role))
    // Router là tài nguyên bên ngoài phải đóng khi thôi dùng: tạo trong render thì StrictMode chạy effect hai lần
    // sẽ đóng mất router đang dùng, nên tạo và đóng cùng trong effect
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setRouter(created)
    return () => {
      created.dispose()
    }
  }, [user.role])

  const session = useMemo<Session>(
    () => ({ user, endAfterPasswordChange }),
    [user, endAfterPasswordChange],
  )

  if (router === null) {
    return null
  }

  return (
    <SessionContext value={session}>
      <RouterProvider router={router} />
    </SessionContext>
  )
}
