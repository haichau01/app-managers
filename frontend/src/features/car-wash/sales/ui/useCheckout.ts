import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router'
import { ApiError } from '../../../../shared/api/ApiError'
import { orderQueryKey, salesApi, type CheckoutRequest, type OrderDetail } from '../salesApi'
import { paymentSuccessPath } from '../salesPaths'
import { useRefreshSales } from './salesQueries'
import { useDraftOrder } from './useDraftOrder'

/** Trạng thái gửi thanh toán ở M06. */
export type CheckoutState =
  | { readonly kind: 'idle' }
  | { readonly kind: 'sending' }
  /** Đã gửi mà chưa rõ máy chủ ghi chưa: đang tự hỏi lại bằng cùng mã lần thanh toán (4.3). */
  | { readonly kind: 'checking' }
  /** Hỏi lại 15 giây vẫn chưa rõ. Giai đoạn 2 chưa có hàng chờ đồng bộ: giữ mã, người bán bấm kiểm tra lại. */
  | { readonly kind: 'unknown' }
  | { readonly kind: 'failed'; readonly error: unknown }

// M06: hỏi lại máy chủ trong 15 giây trước khi báo chưa rõ kết quả
const checkingWindowMs = 15_000
const retryDelayMs = 3_000
const paymentAttemptReusedCode = 'PAYMENT_ATTEMPT_REUSED'

/**
 * Gửi thanh toán (F16–F20). Mã lần thanh toán nằm trong đơn đang nhập, lưu trên máy, nên gửi lại (kể cả sau khi mở lại
 * app) dùng đúng mã cũ và máy chủ trả hoá đơn đã ghi thay vì ghi lần hai (4.3 bước 2, T40).
 */
export function useCheckout() {
  const { startNewOrder, dispatch } = useDraftOrder()
  const queryClient = useQueryClient()
  const refreshSales = useRefreshSales()
  const navigate = useNavigate()
  const [state, setState] = useState<CheckoutState>({ kind: 'idle' })
  const retryTimer = useRef<number | undefined>(undefined)
  const isMounted = useRef(true)

  useEffect(() => {
    isMounted.current = true
    return () => {
      isMounted.current = false
      window.clearTimeout(retryTimer.current)
    }
  }, [])

  async function finish(order: OrderDetail) {
    // M07 đọc hoá đơn máy chủ vừa trả, không cần gọi lại
    queryClient.setQueryData(orderQueryKey(order.id), order)
    await refreshSales()
    // Thay trang thanh toán trong lịch sử: nút Quay lại của máy không mở lại đơn cũ (M07)
    await navigate(paymentSuccessPath(order.id), { replace: true })
    startNewOrder()
  }

  async function send(request: CheckoutRequest, checkingSince: number | null) {
    try {
      const order = await salesApi.checkout(request)
      if (isMounted.current) {
        await finish(order)
      }
    } catch (error) {
      if (!isMounted.current) {
        return
      }
      if (error instanceof ApiError && error.code === paymentAttemptReusedCode) {
        // Mã đã dùng cho đơn khác nên lần trước chắc chắn không thuộc đơn này: lần bấm sau dùng mã mới
        dispatch({ type: 'renewPaymentAttempt', paymentAttemptId: crypto.randomUUID() })
      }
      if (!isResultUncertain(error)) {
        setState({ kind: 'failed', error })
        return
      }
      const since = checkingSince ?? Date.now()
      if (Date.now() - since >= checkingWindowMs) {
        setState({ kind: 'unknown' })
        return
      }
      setState({ kind: 'checking' })
      retryTimer.current = window.setTimeout(() => {
        void send(request, since)
      }, retryDelayMs)
    }
  }

  return {
    state,
    submit(request: CheckoutRequest) {
      setState({ kind: 'sending' })
      void send(request, null)
    },
  }
}

// Không tới được máy chủ, hoặc máy chủ, Caddy lỗi giữa chừng: có thể hoá đơn đã ghi
function isResultUncertain(error: unknown): boolean {
  if (!(error instanceof ApiError)) {
    return false
  }
  return error.status === null || error.status >= 500
}
