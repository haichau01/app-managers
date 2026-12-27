import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/ApiError'
import { errorMessageOf, networkUnavailableMessage } from '../api/errorMessages'
import { formatTime } from '../format/dateTime'
import { homePath } from '../homePath'
import type { ScreenState } from './ScreenState'
import './ScreenStateView.css'

// Tải quá 10 giây thì cho người dùng thử lại (mục 7.0)
export const slowLoadingMilliseconds = 10_000

interface ScreenStateViewProps<TData> {
  state: ScreenState<TData>
  /** Câu giải thích khi chưa có dữ liệu, ví dụ "Hôm nay chưa có hoá đơn". */
  emptyMessage: string
  /** Nút làm việc tiếp theo khi trống, nếu có. */
  emptyAction?: ReactNode
  onRetry: () => void
  children: (data: TData) => ReactNode
}

export function ScreenStateView<TData>({
  state,
  emptyMessage,
  emptyAction,
  onRetry,
  children,
}: ScreenStateViewProps<TData>) {
  switch (state.kind) {
    case 'loading':
      return <LoadingView onRetry={onRetry} />
    case 'empty':
      return (
        <section className="screen-state screen-state-empty">
          <p>{emptyMessage}</p>
          {emptyAction}
        </section>
      )
    case 'error':
      return <ErrorStateView error={state.error} onRetry={onRetry} />
    case 'offline':
      return <OfflineView onRetry={onRetry} />
    case 'forbidden':
      return <ForbiddenView />
    case 'ready':
      return (
        <>
          {state.staleSince !== undefined && <StaleDataNote staleSince={state.staleSince} />}
          {children(state.data)}
        </>
      )
    default:
      return assertNever(state)
  }
}

/** Không có quyền (mục 7.0). Dùng cả cho đường dẫn vai trò không được vào. */
export function ForbiddenView() {
  return (
    <section className="screen-state">
      <p>Bạn không có quyền xem mục này</p>
      <Link className="button" to={homePath}>
        Về Tổng quan
      </Link>
    </section>
  )
}

// Mất mạng khi đang tải là trạng thái mất mạng, máy chủ từ chối vì vai trò là không có quyền;
// chỉ còn lại mới là lỗi (mục 7.0)
function ErrorStateView({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  if (error instanceof ApiError && error.isNetworkUnavailable) {
    return <OfflineView onRetry={onRetry} />
  }
  if (error instanceof ApiError && error.isForbidden) {
    return <ForbiddenView />
  }
  return <ErrorView error={error} onRetry={onRetry} />
}

function LoadingView({ onRetry }: { onRetry: () => void }) {
  const [isSlow, setIsSlow] = useState(false)
  // Tăng mỗi lần bấm Thử lại để đếm lại 10 giây từ đầu, khi người gọi vẫn để trạng thái đang tải
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const timer = setTimeout(() => {
      setIsSlow(true)
    }, slowLoadingMilliseconds)
    return () => {
      clearTimeout(timer)
    }
  }, [attempt])

  const retry = () => {
    setIsSlow(false)
    setAttempt((current) => current + 1)
    onRetry()
  }

  return (
    <section className="screen-state">
      {/* Câu cho trình đọc màn hình; vùng status đọc lên khi câu đổi */}
      <p className="visually-hidden" role="status">
        {isSlow ? 'Tải lâu hơn bình thường.' : 'Đang tải'}
      </p>
      {/* Khung xám giữ chỗ (mục 7.0) */}
      <div className="skeleton" aria-hidden="true" />
      <div className="skeleton" aria-hidden="true" />
      <div className="skeleton" aria-hidden="true" />
      {isSlow && (
        <>
          <p aria-hidden="true">Tải lâu hơn bình thường.</p>
          <RetryButton onRetry={retry} />
        </>
      )}
    </section>
  )
}

function ErrorView({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <section className="screen-state" role="alert">
      <p>{errorMessageOf(error)}</p>
      <RetryButton onRetry={onRetry} />
    </section>
  )
}

function OfflineView({ onRetry }: { onRetry: () => void }) {
  return (
    <section className="screen-state" role="status">
      <p>{networkUnavailableMessage}</p>
      <RetryButton onRetry={onRetry} />
    </section>
  )
}

/** Mục 7.0 "Mất mạng": vẫn hiện dữ liệu cũ nhưng ghi rõ giờ, để không đọc nhầm là số mới. */
function StaleDataNote({ staleSince }: { staleSince: string }) {
  return (
    <p className="note" role="status">
      Chưa tải lại được. Cập nhật lúc {formatTime(staleSince)}
    </p>
  )
}

function RetryButton({ onRetry }: { onRetry: () => void }) {
  return (
    <button type="button" className="button" onClick={onRetry}>
      Thử lại
    </button>
  )
}

// Chỉ in loại trạng thái: thông báo lỗi có thể hiện trên màn hay console, không được kèm dữ liệu
function assertNever(state: never): never {
  throw new Error(`Trạng thái màn chưa được xử lý: ${(state as { kind: string }).kind}`)
}
