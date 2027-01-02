import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState, type ReactNode } from 'react'
import { OfflineSaveNote } from './network/OfflineSaveNote'
import { useOnlineStatus } from './network/useOnlineStatus'
import './DeleteWithConfirm.css'

interface DeleteWithConfirmProps {
  /** Chữ trên nút Xoá và nút xác nhận, ví dụ "Xoá danh mục". */
  buttonLabel: string
  /** Câu hỏi lại: xoá gì, không lấy lại được, và cách thay cho xoá nếu có. */
  question: ReactNode
  /** Ô phải điền trước khi xoá, ví dụ gõ lại mã; máy chủ kiểm tra. */
  confirmField?: ReactNode
  remove: () => Promise<void>
  errorMessageOf: (error: unknown) => string
  onAsk: () => void
  onDeleted: () => Promise<void>
}

/**
 * Xoá hỏi xác nhận vì không lấy lại được. Máy chủ có thể chặn (danh mục còn hàng hoá, hàng hoá đã bán...);
 * khi đó báo lý do ngay dưới nút.
 */
export function DeleteWithConfirm({
  buttonLabel,
  question,
  confirmField,
  remove: removeItem,
  errorMessageOf,
  onAsk,
  onDeleted,
}: DeleteWithConfirmProps) {
  // Xoá cần máy chủ (bảng 4.10): mất mạng thì nút mờ và báo lý do (7.0)
  const isOnline = useOnlineStatus()
  const [isConfirming, setIsConfirming] = useState(false)
  const deleteButtonRef = useRef<HTMLButtonElement>(null)
  const returnFocusToDelete = useRef(false)

  const remove = useMutation({
    mutationFn: removeItem,
    onSuccess: onDeleted,
    onError: () => {
      // Bị chặn thì đóng khung hỏi: câu lỗi nói lý do, nút Xoá trở lại chỗ cũ
      returnFocusToDelete.current = true
      setIsConfirming(false)
    },
  })

  // Huỷ hoặc bị chặn thì khung hỏi biến mất; đưa focus về nút Xoá, không để rơi về đầu trang
  useEffect(() => {
    if (!returnFocusToDelete.current || isConfirming) {
      return
    }
    returnFocusToDelete.current = false
    deleteButtonRef.current?.focus()
  }, [isConfirming])

  return (
    <div className="delete-with-confirm">
      {isConfirming ? (
        <DeleteConfirmPanel
          buttonLabel={buttonLabel}
          question={question}
          confirmField={confirmField}
          isPending={remove.isPending}
          isOnline={isOnline}
          onCancel={() => {
            returnFocusToDelete.current = true
            setIsConfirming(false)
          }}
          onConfirm={() => {
            remove.mutate()
          }}
        />
      ) : (
        <button
          ref={deleteButtonRef}
          type="button"
          className="button button-danger full-width"
          disabled={!isOnline}
          onClick={() => {
            onAsk()
            remove.reset()
            setIsConfirming(true)
          }}
        >
          {buttonLabel}
        </button>
      )}
      <OfflineSaveNote isOnline={isOnline} />
      <p className="form-error" role="alert">
        {remove.isError ? errorMessageOf(remove.error) : ''}
      </p>
    </div>
  )
}

interface DeleteConfirmPanelProps {
  buttonLabel: string
  question: ReactNode
  confirmField: ReactNode
  isPending: boolean
  isOnline: boolean
  onCancel: () => void
  onConfirm: () => void
}

function DeleteConfirmPanel({
  buttonLabel,
  question,
  confirmField,
  isPending,
  isOnline,
  onCancel,
  onConfirm,
}: DeleteConfirmPanelProps) {
  const questionRef = useRef<HTMLParagraphElement>(null)

  // Nút Xoá vừa biến mất: đưa focus vào câu hỏi để trình đọc màn hình đọc đang được hỏi gì
  useEffect(() => {
    questionRef.current?.focus()
  }, [])

  return (
    <section className="confirm-panel" aria-label="Xác nhận xoá">
      <p ref={questionRef} tabIndex={-1}>
        {question}
      </p>
      {confirmField}
      <div className="confirm-actions">
        {/* Ghi đúng việc sẽ xảy ra (8.7); "Huỷ" trong app còn nghĩa là huỷ hoá đơn, huỷ phiếu */}
        <button type="button" className="button" disabled={isPending} onClick={onCancel}>
          Không xoá
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={!isOnline || isPending}
          onClick={onConfirm}
        >
          {isPending ? 'Đang xoá…' : buttonLabel}
        </button>
      </div>
    </section>
  )
}
