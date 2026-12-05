import { useState } from 'react'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { homePath } from '../../shared/homePath'
import { authApi } from './authApi'

/**
 * Đăng xuất (F01, mục 3.3). Xong thì nạp lại trang: bỏ hết dữ liệu của người cũ trong bộ nhớ và dựng lại menu
 * theo người đăng nhập sau. Hỏi Lưu tạm / Bỏ đơn và chặn khi còn đơn chờ đồng bộ (N28) thêm khi có đơn (giai đoạn 2, 4).
 */
export function LogoutButton({ className }: { className: string }) {
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState('')

  async function logOut() {
    setIsSubmitting(true)
    setError('')
    try {
      await authApi.logOut()
    } catch (caught) {
      // Phiên đã hết ở máy chủ thì coi như đã đăng xuất
      if (!(caught instanceof ApiError && caught.isUnauthenticated)) {
        setError(errorMessageOf(caught))
        setIsSubmitting(false)
        return
      }
    }
    window.location.replace(homePath)
  }

  return (
    <>
      <button
        type="button"
        className={className}
        disabled={isSubmitting}
        onClick={() => {
          void logOut()
        }}
      >
        {isSubmitting ? 'Đang đăng xuất…' : 'Đăng xuất'}
      </button>
      {/* Luôn có trong trang để trình đọc màn hình đọc câu lỗi mới */}
      <p className="form-error" role="alert">
        {error}
      </p>
    </>
  )
}
