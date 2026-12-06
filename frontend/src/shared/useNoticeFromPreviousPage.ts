import { useEffect, useState } from 'react'
import { useLocation, useNavigate } from 'react-router'

/** Trang trước gửi câu báo thành công qua `state` khi chuyển trang, ví dụ "Đã đặt lại mật khẩu…". */
export interface NoticeState {
  notice: string
}

/**
 * Câu báo trang trước gửi sang, kèm hàm để trang này đổi hay xoá câu báo.
 * Đặt chữ sau khi trang đã vẽ, để vùng `role="status"` trống lúc mở và trình đọc màn hình đọc câu mới.
 * Đọc xong thì xoá khỏi lịch sử, để tải lại hay bấm lùi về trang này không hiện lại câu cũ.
 */
export function useNoticeFromPreviousPage(): [string, (notice: string) => void] {
  const location = useLocation()
  const navigate = useNavigate()
  const [notice, setNotice] = useState('')

  useEffect(() => {
    const received = readNotice(location.state)
    if (received === undefined) {
      return
    }
    // Câu báo đến từ lịch sử trình duyệt, nằm ngoài React: chép vào state rồi xoá khỏi lịch sử
    // eslint-disable-next-line react-hooks/set-state-in-effect
    setNotice(received)
    void navigate(
      { pathname: location.pathname, search: location.search },
      { replace: true, state: null },
    )
  }, [location, navigate])

  return [notice, setNotice]
}

function readNotice(state: unknown): string | undefined {
  if (typeof state !== 'object' || state === null || !('notice' in state)) {
    return undefined
  }
  return typeof state.notice === 'string' ? state.notice : undefined
}
