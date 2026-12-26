import { useEffect, useRef, useState } from 'react'
import { Sheet } from '../../../shared/sheet/Sheet'
import type { BillDetail, Fund } from '../rentalApi'
import { drawBillCanvas } from './billImage'

interface BillImagePreviewSheetProps {
  bill: BillDetail
  propertyName: string
  funds: readonly Fund[]
  onClose: () => void
}

/** Xem ảnh hoá đơn đúng như khách sẽ nhận, trước khi gửi (PF16). */
export function BillImagePreviewSheet({
  bill,
  propertyName,
  funds,
  onClose,
}: BillImagePreviewSheetProps) {
  const imageRef = useRef<HTMLDivElement>(null)
  const [isFailed, setIsFailed] = useState(false)

  useEffect(() => {
    let isClosed = false
    // Gắn thẳng canvas: trang không cho phép ảnh dạng blob (Content-Security-Policy)
    drawBillCanvas(bill, propertyName, funds)
      .then((canvas) => {
        if (!isClosed) {
          imageRef.current?.replaceChildren(canvas)
        }
      })
      .catch(() => {
        if (!isClosed) {
          setIsFailed(true)
        }
      })
    return () => {
      isClosed = true
    }
  }, [bill, propertyName, funds])

  return (
    <Sheet title="Xem trước ảnh hoá đơn" onClose={onClose}>
      {isFailed ? (
        <p className="form-error" role="alert">
          Máy không vẽ được ảnh. Bấm Gửi bằng chữ.
        </p>
      ) : (
        <div
          ref={imageRef}
          className="bill-image-preview"
          role="img"
          aria-label={`Ảnh hoá đơn ${bill.code}`}
        />
      )}
    </Sheet>
  )
}
