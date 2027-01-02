import { useMutation } from '@tanstack/react-query'
import { useOnlineStatus } from './network/useOnlineStatus'

interface RestoreButtonProps {
  /** Tên mục sẽ khôi phục, cho trình đọc màn hình. */
  name: string
  restore: () => Promise<void>
  errorMessageOf: (error: unknown) => string
  onRestored: () => Promise<void>
}

/** Nút Khôi phục ở Thùng rác; bị chặn thì báo lý do ngay dưới nút. */
export function RestoreButton({
  name,
  restore,
  errorMessageOf: messageOf,
  onRestored,
}: RestoreButtonProps) {
  const isOnline = useOnlineStatus()
  const mutation = useMutation({ mutationFn: restore, onSuccess: onRestored })

  return (
    <div>
      <button
        type="button"
        className="button full-width"
        disabled={mutation.isPending || !isOnline}
        aria-label={`Khôi phục ${name}`}
        onClick={() => {
          mutation.mutate()
        }}
      >
        {mutation.isPending ? 'Đang khôi phục...' : 'Khôi phục'}
      </button>
      <p className="form-error" role="alert">
        {mutation.error && messageOf(mutation.error)}
      </p>
    </div>
  )
}
