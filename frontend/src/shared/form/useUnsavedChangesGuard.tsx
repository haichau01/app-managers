import { useEffect, useRef, type ReactNode } from 'react'
import { useBlocker, type Location } from 'react-router'
import { LeavePrompt } from './LeavePrompt'

export function isOtherPage(current: Location, next: Location): boolean {
  return current.pathname !== next.pathname
}

export function isOtherLocation(current: Location, next: Location): boolean {
  return isOtherPage(current, next) || current.search !== next.search
}

/**
 * Thoát khi chưa lưu thì hỏi lại (M11). Chặn mọi cách rời trang trong app: nút quay lại, menu, nút Back của máy.
 * Đóng tab hay tải lại trang thì trình duyệt tự hỏi.
 * @param isLeaving Chuyển đi đâu thì coi là rời form; mặc định là sang trang khác. Form là một bước `?step=` của trang thì
 * dùng `isOtherLocation`.
 * @returns `prompt`: khung hỏi, đặt gần đầu form; `allowLeaving`: gọi ngay trước khi lưu rồi chuyển trang;
 * `blockLeaving`: gọi khi lưu lỗi hoặc ở lại trang để nhập tiếp, để lại hỏi khi thoát.
 */
export function useUnsavedChangesGuard(
  hasUnsavedChanges: boolean,
  isLeaving: (current: Location, next: Location) => boolean = isOtherPage,
): {
  prompt: ReactNode
  allowLeaving: () => void
  blockLeaving: () => void
} {
  // Ref thay cho state: lưu xong thì chuyển trang ngay, chưa kịp vẽ lại với giá trị mới
  const isLeavingAllowed = useRef(false)
  const blocker = useBlocker(
    ({ currentLocation, nextLocation }) =>
      hasUnsavedChanges && !isLeavingAllowed.current && isLeaving(currentLocation, nextLocation),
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
