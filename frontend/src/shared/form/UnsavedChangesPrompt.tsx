import { useQueryClient } from '@tanstack/react-query'
import { isOtherPage, useUnsavedChangesGuard } from './useUnsavedChangesGuard'

interface UnsavedChangesPromptProps {
  hasChanges: boolean
}

/** Khung hỏi khi rời form chưa lưu, đặt gần đầu form lưu bằng `useMutation` và tự chuyển trang trong `onSuccess`. */
export function UnsavedChangesPrompt({ hasChanges }: UnsavedChangesPromptProps) {
  const queryClient = useQueryClient()
  // Hỏi thẳng queryClient thay cho `isPending`: lưu xong thì chuyển trang ngay, chưa kịp vẽ lại với giá trị mới
  return useUnsavedChangesGuard(
    hasChanges,
    (current, next) => isOtherPage(current, next) && queryClient.isMutating() === 0,
  ).prompt
}
