import { useState } from 'react'
import { ImpactSheet } from './ImpactSheet'
import type { TrashApi, TrashKind } from './trashApi'

interface DeleteButtonProps {
  api: TrashApi
  kind: TrashKind
  entityId: number
  /** Chữ trên nút và tên bảng, ví dụ "Xoá khách hàng". */
  label: string
  /** Tên mục, cho trình đọc màn hình khi danh sách có nhiều nút giống nhau. */
  itemName?: string
  /** Chỗ khôi phục, ví dụ "Thêm → Thùng rác". */
  trashPlace: string
  className?: string
  /** Đã xoá: chuyển trang, làm mới, báo thành công. */
  onDeleted: () => Promise<void>
}

/** Nút xoá dùng chung (mục 4.12): luôn mở bảng ảnh hưởng trước, xoá thì vào Thùng rác 30 ngày. */
export function DeleteButton({
  api,
  kind,
  entityId,
  label,
  itemName,
  trashPlace,
  className = 'button button-danger',
  onDeleted,
}: DeleteButtonProps) {
  const [isOpen, setIsOpen] = useState(false)

  return (
    <>
      <button
        type="button"
        className={className}
        aria-label={itemName === undefined ? undefined : `${label} ${itemName}`}
        onClick={() => {
          setIsOpen(true)
        }}
      >
        {label}
      </button>
      {isOpen && (
        <ImpactSheet
          title={itemName === undefined ? label : `${label} ${itemName}`}
          confirmLabel={label}
          loadImpact={(signal) => api.deletionImpact(kind, entityId, signal)}
          confirm={(impact, confirmedName) =>
            api.remove(kind, entityId, confirmedName, impact.fingerprint)
          }
          onDone={async () => {
            setIsOpen(false)
            await onDeleted()
          }}
          onClose={() => {
            setIsOpen(false)
          }}
          note={`Khôi phục được trong 30 ngày ở ${trashPlace}. Hết hạn thì mất hẳn.`}
        />
      )}
    </>
  )
}
