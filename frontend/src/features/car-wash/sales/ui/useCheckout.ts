import { useQueryClient } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'
import { useBlocker, useNavigate } from 'react-router'
import { useSession } from '../../../auth/session'
import { ApiError } from '../../../../shared/api/ApiError'
import { isResultUncertain } from '../../../../shared/api/sendUntilKnown'
import {
  keepOfflineSale,
  keepUnconfirmedDebt,
  type UnsentSale,
} from '../../offline-sync/keepOfflineOrder'
import { offlineSavedPath, syncPath } from '../../offline-sync/offlineSyncPaths'
import { offlineOrdersQueryKey } from '../../offline-sync/useOfflineOrders'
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
  | { readonly kind: 'failed'; readonly error: unknown }

/** Máy chưa kết nối máy chủ lần nào: chưa có mã thiết bị nên chưa lưu được đơn ngoại tuyến (mục 4.10, quy tắc 2). */
export class DeviceNotConnectedError extends Error {
  constructor() {
    super(
      'Máy này chưa kết nối máy chủ lần nào nên chưa lưu được đơn khi mất mạng. Có mạng lại thì bấm Hoàn tất.',
    )
    this.name = 'DeviceNotConnectedError'
  }
}

// M06: hỏi lại máy chủ trong 15 giây rồi mới lưu chờ đồng bộ
const checkingWindowMs = 15_000
const retryDelayMs = 3_000
const paymentAttemptReusedCode = 'PAYMENT_ATTEMPT_REUSED'

/**
 * Gửi thanh toán (F16–F20). Mã lần thanh toán nằm trong đơn đang nhập, lưu trên máy, nên gửi lại (kể cả sau khi mở lại
 * app) dùng đúng mã cũ và máy chủ trả hoá đơn đã ghi thay vì ghi lần hai (4.3 bước 2, T40). Không tới được máy chủ thì
 * lưu đơn chờ đồng bộ với cùng mã (mục 4.10, quy tắc 1); đơn có ghi nợ thì chờ xác nhận.
 */
export function useCheckout() {
  const { startNewOrder, dispatch } = useDraftOrder()
  const { user } = useSession()
  const queryClient = useQueryClient()
  const refreshSales = useRefreshSales()
  const navigate = useNavigate()
  const [state, setState] = useState<CheckoutState>({ kind: 'idle' })
  const retryTimer = useRef<number | undefined>(undefined)
  const isMounted = useRef(true)

  // Rời M06 lúc chưa rõ kết quả là đơn đã thu tiền không vào hàng chờ đồng bộ: chặn cả menu và nút Back của máy (4.3, 4.10).
  // Nhiều nhất 15 giây là có hoá đơn hoặc đơn chờ. Ref thay cho state vì có kết quả thì chuyển trang ngay
  const isInFlight = useRef(false)
  const blocker = useBlocker(() => isInFlight.current)
  useEffect(() => {
    if (blocker.state === 'blocked') {
      blocker.reset()
    }
  }, [blocker])

  function fail(error: unknown) {
    isInFlight.current = false
    setState({ kind: 'failed', error })
  }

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
    isInFlight.current = false
    // Thay trang thanh toán trong lịch sử: nút Quay lại của máy không mở lại đơn cũ (M07)
    await navigate(paymentSuccessPath(order.id), { replace: true })
    startNewOrder()
  }

  async function keepOnDevice(sale: UnsentSale) {
    const isDebt = sale.checkout.debtCustomerId !== undefined
    let kept
    try {
      kept = isDebt ? await keepUnconfirmedDebt(sale) : await keepOfflineSale(sale)
    } catch (error) {
      fail(error)
      return
    }
    if (kept === null) {
      fail(new DeviceNotConnectedError())
      return
    }
    await queryClient.invalidateQueries({ queryKey: offlineOrdersQueryKey })
    isInFlight.current = false
    // Đơn ghi nợ chưa rõ kết quả không mở M07 mà vào M25 "Chờ xác nhận" (M06)
    await navigate(isDebt ? syncPath : offlineSavedPath(kept.paymentAttemptId), { replace: true })
    startNewOrder()
  }

  async function send(sale: UnsentSale, submittedAt: number) {
    try {
      const order = await salesApi.checkout(sale.checkout)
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
        fail(error)
        return
      }
      if (Date.now() - submittedAt >= checkingWindowMs) {
        await keepOnDevice(sale)
        return
      }
      setState({ kind: 'checking' })
      retryTimer.current = window.setTimeout(() => {
        void send(sale, submittedAt)
      }, retryDelayMs)
    }
  }

  return {
    state,
    submit(checkout: CheckoutRequest, paymentMethodNames: readonly string[]) {
      isInFlight.current = true
      setState({ kind: 'sending' })
      const sale: UnsentSale = {
        checkout,
        sellerId: user.userId,
        sellerName: user.fullName,
        paymentMethodNames,
        soldOnPhoneAt: Date.now(),
      }
      // Máy báo mất mạng thì lưu ngay, không chờ 15 giây (mục 4.10); khi mất mạng không ghi nợ nên đơn luôn thu đủ
      if (!navigator.onLine && checkout.debtCustomerId === undefined) {
        void keepOnDevice(sale)
        return
      }
      void send(sale, Date.now())
    },
  }
}
