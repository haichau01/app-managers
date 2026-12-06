import {
  useCallback,
  useEffect,
  useMemo,
  useReducer,
  useRef,
  useState,
  type ReactNode,
} from 'react'
import { useLocation } from 'react-router'
import { useSession } from '../../../auth/session'
import {
  createDraftOrder,
  draftOrderReducer,
  type DraftOrder,
  type DraftOrderAction,
} from '../domain/draftOrder'
import { draftOrderStore } from '../infrastructure/draftOrderStore'
import { newOrderPath } from '../salesPaths'
import { DraftOrderContext, type DraftOrderContextValue } from './useDraftOrder'

type ProviderAction =
  | { readonly type: 'loaded'; readonly draft: DraftOrder }
  | { readonly type: 'change'; readonly action: DraftOrderAction }

function providerReducer(state: DraftOrder | null, action: ProviderAction): DraftOrder | null {
  if (action.type === 'loaded') {
    return action.draft
  }
  return state === null ? null : draftOrderReducer(state, action.action)
}

// Đi qua M10, M11 từ M03 rồi quay lại vẫn là cùng đơn, không hỏi lại (F09)
const orderFlowPaths = [newOrderPath, '/categories', '/products']

function isInOrderFlow(pathname: string): boolean {
  return orderFlowPaths.some((path) => pathname === path || pathname.startsWith(`${path}/`))
}

/** Giữ đơn đang nhập cho M03–M06, đọc và lưu xuống máy sau mỗi thay đổi (4.10 "Tự lưu", F38). */
export function DraftOrderProvider({ children }: { children: ReactNode }) {
  const { user } = useSession()
  const [draft, dispatchToProvider] = useReducer(providerReducer, null)
  const [isResumeChoicePending, setIsResumeChoicePending] = useState(false)
  const [isDeviceSaveFailing, setIsDeviceSaveFailing] = useState(false)
  const loadedFromDevice = useRef(false)
  const { pathname } = useLocation()
  const previousPathname = useRef(pathname)

  useEffect(() => {
    let isCurrent = true
    draftOrderStore.load(user.userId).then(
      (stored) => {
        if (!isCurrent) {
          return
        }
        loadedFromDevice.current = true
        setIsResumeChoicePending(stored !== null && stored.lines.length > 0)
        dispatchToProvider({
          type: 'loaded',
          draft: stored ?? createDraftOrder(user.userId, crypto.randomUUID()),
        })
      },
      () => {
        if (!isCurrent) {
          return
        }
        // Không đọc được máy: vẫn bán được với đơn mới trong bộ nhớ, và báo để người bán biết đơn chưa được giữ
        loadedFromDevice.current = true
        setIsDeviceSaveFailing(true)
        dispatchToProvider({
          type: 'loaded',
          draft: createDraftOrder(user.userId, crypto.randomUUID()),
        })
      },
    )
    return () => {
      isCurrent = false
    }
  }, [user.userId])

  // Tự lưu: mọi thay đổi xuống máy ngay, không cần bấm nút
  useEffect(() => {
    if (draft !== null && loadedFromDevice.current) {
      draftOrderStore.save(draft).then(
        () => {
          setIsDeviceSaveFailing(false)
        },
        () => {
          setIsDeviceSaveFailing(true)
        },
      )
    }
  }, [draft])

  // Rời M03–M06 mà đơn còn dòng: lần sau bấm Tạo đơn thì hỏi (mục 3.3)
  useEffect(() => {
    const wasInFlow = isInOrderFlow(previousPathname.current)
    previousPathname.current = pathname
    if (wasInFlow && !isInOrderFlow(pathname) && (draft?.lines.length ?? 0) > 0) {
      setIsResumeChoicePending(true)
    }
  }, [pathname, draft?.lines.length])

  const dispatch = useCallback((action: DraftOrderAction) => {
    dispatchToProvider({ type: 'change', action })
  }, [])

  const value = useMemo<DraftOrderContextValue>(
    () => ({
      draft,
      dispatch,
      startNewOrder: () => {
        setIsResumeChoicePending(false)
        dispatchToProvider({
          type: 'loaded',
          draft: createDraftOrder(user.userId, crypto.randomUUID()),
        })
      },
      replaceDraft: (next) => {
        setIsResumeChoicePending(false)
        dispatchToProvider({ type: 'loaded', draft: next })
      },
      isResumeChoicePending,
      isDeviceSaveFailing,
      resume: () => {
        setIsResumeChoicePending(false)
      },
    }),
    [draft, dispatch, isResumeChoicePending, isDeviceSaveFailing, user.userId],
  )

  return <DraftOrderContext value={value}>{children}</DraftOrderContext>
}
