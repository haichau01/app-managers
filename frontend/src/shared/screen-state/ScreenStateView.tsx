import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../api/ApiError'
import { errorMessageOf } from '../api/errorMessages'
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
        <section className="screen-state">
          <p>{emptyMessage}</p>
          {emptyAction}
        </section>
      )
    case 'error':
      return isNetworkUnavailable(state.error) ? (
        <OfflineView onRetry={onRetry} />
      ) : (
        <ErrorView error={state.error} onRetry={onRetry} />
      )
    case 'offline':
      return <OfflineView onRetry={onRetry} />
    case 'forbidden':
      return <ForbiddenView />
    case 'ready':
      return children(state.data)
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

// Mất mạng khi đang tải là trạng thái mất mạng, không phải lỗi máy chủ
function isNetworkUnavailable(error: unknown): boolean {
  return error instanceof ApiError && error.isNetworkUnavailable
}

function LoadingView({ onRetry }: { onRetry: () => void }) {
  const [isSlow, setIsSlow] = useState(false)

  useEffect(() => {
    const timer = setTimeout(() => {
      setIsSlow(true)
    }, slowLoadingMilliseconds)
    return () => {
      clearTimeout(timer)
    }
  }, [])

  return (
    <section className="screen-state" aria-busy="true">
      <p className="visually-hidden">Đang tải</p>
      {/* Khung xám giữ chỗ (mục 7.0) */}
      <div className="skeleton" aria-hidden="true" />
      <div className="skeleton" aria-hidden="true" />
      <div className="skeleton" aria-hidden="true" />
      {isSlow && (
        <>
          <p>Tải lâu hơn bình thường.</p>
          <RetryButton onRetry={onRetry} />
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
    <section className="screen-state">
      <p>Đang ngoại tuyến. Mục này cần có mạng để xem.</p>
      <RetryButton onRetry={onRetry} />
    </section>
  )
}

function RetryButton({ onRetry }: { onRetry: () => void }) {
  return (
    <button type="button" className="button" onClick={onRetry}>
      Thử lại
    </button>
  )
}

function assertNever(state: never): never {
  throw new Error(`Trạng thái màn chưa được xử lý: ${JSON.stringify(state)}`)
}
