import { useRef, useState } from 'react'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { ConfirmPanel } from '../../shared/ConfirmPanel'
import { homePath } from '../../shared/homePath'
import { reloadPageAt } from '../../shared/reloadPageAt'
import { authApi } from './authApi'
import { useLogoutGuard, type LogoutGuard } from './logoutGuard'
import { signedInUserCopy } from './signedInUserCopy'

/**
 * Đăng xuất (F01, mục 3.3). Còn đơn đang nhập thì hỏi Lưu tạm / Bỏ đơn / Ở lại (N28). Xong thì xoá dữ liệu bán hàng trên
 * máy rồi nạp lại trang: bỏ hết dữ liệu của người cũ trong bộ nhớ và dựng lại menu theo người đăng nhập sau. Phiên đã
 * hết ở máy chủ thì máy chủ vẫn trả 204 và xoá cookie. Còn đơn chờ đồng bộ thì không đăng xuất (mục 4.10, quy tắc 7).
 */
export function LogoutButton({ className }: { className: string }) {
  const guard = useLogoutGuard()
  const logoutButtonRef = useRef<HTMLButtonElement>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [isAsking, setIsAsking] = useState(false)
  const [error, setError] = useState('')

  async function run(work: () => Promise<void>) {
    setIsSubmitting(true)
    setError('')
    try {
      await work()
    } catch (caught) {
      setError(errorMessageOf(caught))
      setIsSubmitting(false)
      return
    }
    reloadPageAt(homePath)
  }

  return (
    <>
      <button
        ref={logoutButtonRef}
        type="button"
        className={className}
        disabled={isSubmitting}
        onClick={() => {
          if (guard !== null && guard.waitingSyncCount > 0) {
            setError(
              `Còn ${String(guard.waitingSyncCount)} đơn chờ đồng bộ. Đồng bộ xong mới đăng xuất được.`,
            )
            return
          }
          if (guard?.hasUnfinishedOrder) {
            setIsAsking(true)
            return
          }
          void run(() => logOut(guard))
        }}
      >
        {isSubmitting ? 'Đang đăng xuất…' : 'Đăng xuất'}
      </button>
      {isAsking && guard && (
        <ConfirmPanel
          label="Đơn đang nhập"
          question="Bạn đang có đơn chưa xong. Đăng xuất thì đơn trên máy sẽ bị xoá."
        >
          <div className="confirm-actions">
            {guard.canSaveUnfinishedOrder && (
              <button
                type="button"
                className="button"
                disabled={isSubmitting}
                onClick={() => {
                  void run(async () => {
                    await guard.saveUnfinishedOrder()
                    await logOut(guard)
                  })
                }}
              >
                Lưu tạm
              </button>
            )}
            <button
              type="button"
              className="button button-danger"
              disabled={isSubmitting}
              onClick={() => {
                void run(() => logOut(guard))
              }}
            >
              Bỏ đơn
            </button>
            <button
              type="button"
              className="button"
              onClick={() => {
                setIsAsking(false)
                logoutButtonRef.current?.focus()
              }}
            >
              Ở lại
            </button>
          </div>
        </ConfirmPanel>
      )}
      {/* Luôn có trong trang để trình đọc màn hình đọc câu lỗi mới */}
      <p className="form-error" role="alert">
        {error}
      </p>
    </>
  )
}

async function logOut(guard: LogoutGuard | null) {
  await authApi.logOut()
  // Không để máy mở lại app bằng người vừa đăng xuất khi mất mạng (mục 4.10)
  await signedInUserCopy.remove()
  await guard?.clearDeviceData()
}
