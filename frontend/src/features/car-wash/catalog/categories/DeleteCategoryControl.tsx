import { useMutation } from '@tanstack/react-query'
import { useEffect, useRef, useState } from 'react'

interface DeleteCategoryControlProps {
  categoryName: string
  deleteCategory: () => Promise<void>
  errorMessageOf: (error: unknown) => string
  onAsk: () => void
  onDeleted: () => Promise<void>
}

/**
 * Xoá hỏi xác nhận vì không lấy lại được. Máy chủ chặn khi còn sản phẩm, thư mục con hay đã từng bán (F04);
 * khi đó báo lý do và gợi ý ẩn thư mục (M10).
 */
export function DeleteCategoryControl({
  categoryName,
  deleteCategory,
  errorMessageOf,
  onAsk,
  onDeleted,
}: DeleteCategoryControlProps) {
  const [isConfirming, setIsConfirming] = useState(false)
  const deleteButtonRef = useRef<HTMLButtonElement>(null)
  const returnFocusToDelete = useRef(false)

  const remove = useMutation({
    mutationFn: deleteCategory,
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
    <div className="category-delete">
      {isConfirming ? (
        <DeleteConfirmPanel
          categoryName={categoryName}
          isPending={remove.isPending}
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
          onClick={() => {
            onAsk()
            remove.reset()
            setIsConfirming(true)
          }}
        >
          Xoá thư mục
        </button>
      )}
      <p className="form-error" role="alert">
        {remove.isError ? errorMessageOf(remove.error) : ''}
      </p>
    </div>
  )
}

interface DeleteConfirmPanelProps {
  categoryName: string
  isPending: boolean
  onCancel: () => void
  onConfirm: () => void
}

function DeleteConfirmPanel({
  categoryName,
  isPending,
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
        Xoá thư mục <strong>{categoryName}</strong>? Không lấy lại được. Nếu chỉ muốn thư mục không
        hiện ở màn bán hàng, hãy ẩn thư mục.
      </p>
      <div className="confirm-actions">
        {/* Ghi đúng việc sẽ xảy ra (8.7); "Huỷ" trong app còn nghĩa là huỷ hoá đơn, huỷ phiếu */}
        <button type="button" className="button" disabled={isPending} onClick={onCancel}>
          Không xoá
        </button>
        <button
          type="button"
          className="button button-danger"
          disabled={isPending}
          onClick={onConfirm}
        >
          {isPending ? 'Đang xoá…' : 'Xoá thư mục'}
        </button>
      </div>
    </section>
  )
}
