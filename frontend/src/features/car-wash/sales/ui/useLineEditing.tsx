import { useEffect, useRef, useState, type ReactNode } from 'react'
import { newLineOf, type DraftOrderLine } from '../domain/draftOrder'
import type { SalesProduct } from '../salesApi'
import { LineEditorSheet } from './LineEditorSheet'
import { useDraftOrder } from './useDraftOrder'

// M05: Xoá dòng cho Hoàn tác trong 5 giây
const undoMilliseconds = 5_000

interface RemovedLine {
  readonly line: DraftOrderLine
  readonly index: number
}

/**
 * Mở M05 cho một dòng có sẵn hoặc một dòng mới của sản phẩm nhập giá khi bán (M03 nút +). Trả về bảng trượt và dải
 * Hoàn tác để trang đặt vào.
 */
export function useLineEditing(): {
  openLine: (line: DraftOrderLine) => void
  openNewLine: (product: SalesProduct) => void
  removeLine: (line: DraftOrderLine) => void
  sheets: ReactNode
} {
  const { draft, dispatch } = useDraftOrder()
  const [editing, setEditing] = useState<{ line: DraftOrderLine; isInOrder: boolean } | null>(null)
  const [removed, setRemoved] = useState<RemovedLine | null>(null)
  const undoTimer = useRef<number | undefined>(undefined)

  // Rời màn thì bỏ hẹn giờ ẩn Hoàn tác
  useEffect(
    () => () => {
      window.clearTimeout(undoTimer.current)
    },
    [],
  )

  function removeLine(line: DraftOrderLine) {
    const index = draft?.lines.findIndex((candidate) => candidate.key === line.key) ?? -1
    dispatch({ type: 'removeLine', key: line.key })
    setEditing(null)
    setRemoved({ line, index: Math.max(index, 0) })
    window.clearTimeout(undoTimer.current)
    undoTimer.current = window.setTimeout(() => {
      setRemoved(null)
    }, undoMilliseconds)
  }

  const sheets = (
    <>
      {editing && (
        <LineEditorSheet
          line={editing.line}
          isInOrder={editing.isInOrder}
          onClose={() => {
            setEditing(null)
          }}
          onRemove={() => {
            removeLine(editing.line)
          }}
          onSave={(line) => {
            dispatch(editing.isInOrder ? { type: 'updateLine', line } : { type: 'addLine', line })
            setEditing(null)
          }}
        />
      )}
      <div className="undo-bar" role="status">
        {removed && (
          <>
            <span>Đã xoá {removed.line.productName}</span>
            <button
              type="button"
              className="button"
              onClick={() => {
                dispatch({ type: 'restoreLine', line: removed.line, index: removed.index })
                setRemoved(null)
              }}
            >
              Hoàn tác
            </button>
          </>
        )}
      </div>
    </>
  )

  return {
    openLine: (line) => {
      setEditing({ line, isInOrder: true })
    },
    openNewLine: (product) => {
      setEditing({ line: newLineOf(product, crypto.randomUUID()), isInOrder: false })
    },
    removeLine,
    sheets,
  }
}
