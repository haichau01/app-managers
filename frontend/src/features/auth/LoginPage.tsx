import { useEffect, useRef, useState, type SubmitEvent } from 'react'
import { flushSync } from 'react-dom'
import { appName } from '../../shared/PageHeading'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { RequiredField } from '../../shared/form/RequiredField'
import { OfflineBanner } from '../../shared/network/OfflineBanner'
import { authApi, type CurrentUser } from './authApi'
import { PasswordInput } from './PasswordInput'
import './LoginPage.css'

interface LoginPageProps {
  /** Tên tiệm ở đầu M01; chưa có thì hiện tên app. */
  shopName?: string
  /** Câu báo vì sao phải đăng nhập lại: phiên đã hết, vừa đổi mật khẩu. */
  notice?: string
  onLoggedIn: (user: CurrentUser) => void
}

interface EmptyFieldErrors {
  username?: string
  password?: string
}

/** M01 Đăng nhập. */
export function LoginPage({ shopName, notice, onLoggedIn }: LoginPageProps) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [emptyFieldErrors, setEmptyFieldErrors] = useState<EmptyFieldErrors>({})
  const [loginError, setLoginError] = useState('')
  const [isSubmitting, setIsSubmitting] = useState(false)
  const usernameRef = useRef<HTMLInputElement>(null)
  const passwordRef = useRef<HTMLInputElement>(null)

  const headingRef = useRef<HTMLHeadingElement>(null)

  useEffect(() => {
    document.title = `Đăng nhập – ${appName}`
  }, [])

  // Bị đưa về đây giữa chừng (phiên hết, vừa đổi mật khẩu): đưa focus lên đầu trang để trình đọc màn hình
  // đọc tên trang và câu báo ngay dưới, thay vì im lặng
  useEffect(() => {
    if (notice) {
      headingRef.current?.focus()
    }
  }, [notice])

  async function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setLoginError('')

    // M01: hai ô không trống
    const errors = findEmptyFields(username, password)
    // Vẽ ngay để ô đã trỏ tới câu lỗi (aria-describedby) khi nhận focus, trình đọc màn hình đọc kèm lỗi
    flushSync(() => {
      setEmptyFieldErrors(errors)
    })
    if (errors.username) {
      usernameRef.current?.focus()
      return
    }
    if (errors.password) {
      passwordRef.current?.focus()
      return
    }

    setIsSubmitting(true)
    try {
      const user = await authApi.logIn(username, password)
      onLoggedIn(user)
    } catch (error) {
      setLoginError(errorMessageOf(error))
      setIsSubmitting(false)
    }
  }

  return (
    <div className="app-layout login-screen">
      <OfflineBanner />
      <main className="login-page">
        <img className="login-app-icon" src="/icon.svg" alt="" width="64" height="64" />
        {/* M01: tên tiệm; chưa chạy init hoặc chưa lấy được thì hiện tên app */}
        <h1 ref={headingRef} tabIndex={-1}>
          {shopName ?? appName}
        </h1>
        <p className="note login-subtitle">Đăng nhập để bán hàng</p>
        {notice && (
          <p className="login-notice" role="status">
            {notice}
          </p>
        )}
        <form
          className="form login-card"
          noValidate
          onSubmit={(event) => {
            void handleSubmit(event)
          }}
        >
          <RequiredField
            id="login-username"
            label="Tên đăng nhập"
            error={emptyFieldErrors.username}
          >
            {(describedBy) => (
              <input
                ref={usernameRef}
                id="login-username"
                className="text-input"
                type="text"
                value={username}
                onChange={(event) => {
                  setUsername(event.target.value)
                }}
                autoComplete="username"
                autoCapitalize="none"
                autoCorrect="off"
                spellCheck={false}
                aria-required="true"
                aria-invalid={emptyFieldErrors.username !== undefined}
                aria-describedby={describedBy}
              />
            )}
          </RequiredField>
          <RequiredField id="login-password" label="Mật khẩu" error={emptyFieldErrors.password}>
            {(describedBy) => (
              <PasswordInput
                ref={passwordRef}
                id="login-password"
                value={password}
                onChange={setPassword}
                autoComplete="current-password"
                describedBy={describedBy}
                isInvalid={emptyFieldErrors.password !== undefined}
              />
            )}
          </RequiredField>
          {/* Luôn có trong trang để trình đọc màn hình đọc câu lỗi mới */}
          <p className="form-error login-error" role="alert">
            {loginError}
          </p>
          <button type="submit" className="button-primary full-width" disabled={isSubmitting}>
            {isSubmitting ? 'Đang đăng nhập…' : 'Đăng nhập'}
          </button>
        </form>
        <ForgotPasswordHelp />
      </main>
    </div>
  )
}

function findEmptyFields(username: string, password: string): EmptyFieldErrors {
  return {
    username: username.trim() === '' ? 'Nhập tên đăng nhập' : undefined,
    password: password === '' ? 'Nhập mật khẩu' : undefined,
  }
}

/** Quên mật khẩu: chỉ hướng dẫn, không tự đặt lại (M01, mục 16.6). */
function ForgotPasswordHelp() {
  return (
    <details className="forgot-password">
      <summary>Quên mật khẩu</summary>
      <ul>
        <li>Thu ngân: nhờ chủ tiệm đặt lại mật khẩu.</li>
        <li>Chủ tiệm: nhờ người quản trị máy chủ đặt lại mật khẩu.</li>
      </ul>
    </details>
  )
}
