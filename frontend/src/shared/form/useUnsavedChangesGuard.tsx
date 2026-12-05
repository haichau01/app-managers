import { useEffect, useRef, type ReactNode } from 'react'
import { useBlocker } from 'react-router'
import { LeavePrompt } from './LeavePrompt'

/**
 * Thoát khi chưa lưu thì hỏi lại (M11). Chặn mọi cách rời trang trong app: nút quay lại, menu, nút Back của máy.
 * Đóng tab hay tải lại trang thì trình duyệt tự hỏi.
 * @returns `prompt`: khung hỏi, đặt gần đầu form; `allowLeaving`: gọi ngay trước khi lưu rồi chuyển trang;
 * `blockLeaving`: gọi khi lưu lỗi hoặc ở lại trang để nhập tiếp, để lại hỏi khi thoát.
 */
export function useUnsavedChangesGuard(hasUnsavedChanges: boolean): {
  prompt: ReactNode
  allowLeaving: () => void
  blockLeaving: () => void
} {
  // Ref thay cho state: lưu xong thì chuyển trang ngay, chưa kịp vẽ lại với giá trị mới
  const isLeavingAllowed = useRef(false)
  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      hasUnsavedChanges &&
      !isLeavingAllowed.current &&
      currentLocation.pathname !== nextLocation.pathname,
  )

  useEffect(() => {
    if (!hasUnsavedChanges) {
      return
    }
    const warnBeforeUnload = (event: BeforeUnloadEvent) => {
      event.preventDefault()
    }
    window.addEventListener('beforeunload', warnBeforeUnload)
    return () => {
      window.removeEventListener('beforeunload', warnBeforeUnload)
    }
  }, [hasUnsavedChanges])

  const prompt =
    blocker.state === 'blocked' ? (
      <LeavePrompt
        onStay={() => {
          blocker.reset()
        }}
        onLeave={() => {
          blocker.proceed()
        }}
      />
    ) : null

  return {
    prompt,
    allowLeaving: () => {
      isLeavingAllowed.current = true
    },
    blockLeaving: () => {
      isLeavingAllowed.current = false
    },
  }
}
