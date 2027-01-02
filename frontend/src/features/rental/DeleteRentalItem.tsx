import { useNavigate } from 'react-router'
import { DeleteButton } from '../../shared/trash/DeleteButton'
import { rentalTrashApi, type RentalTrashKind } from '../../shared/trash/trashApi'
import { useRefreshEverything } from '../../shared/trash/useRefreshEverything'
import type { NoticeState } from '../../shared/useNoticeFromPreviousPage'
import { usePropertyScope } from './properties/usePropertyScope'

interface DeleteRentalItemProps {
  kind: RentalTrashKind
  entityId: number
  label: string
  /** Tên mục trong câu báo thành công. */
  name: string
  isInList?: boolean
  /** Trang mở sau khi xoá; bỏ trống thì ở lại trang này. */
  nextPath?: string
  onDeleted?: () => void
}

/** Nút xoá của nhà trọ đang mở (PF26): bảng ảnh hưởng, rồi vào Thùng rác. */
export function DeleteRentalItem({
  kind,
  entityId,
  label,
  name,
  isInList = false,
  nextPath,
  onDeleted,
}: DeleteRentalItemProps) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const refreshEverything = useRefreshEverything()

  return (
    <DeleteButton
      api={rentalTrashApi(property.id)}
      kind={kind}
      entityId={entityId}
      label={label}
      itemName={isInList ? name : undefined}
      trashPlace="Cài đặt → Thùng rác"
      onDeleted={async () => {
        onDeleted?.()
        // Chuyển trang trước: làm mới trước thì trang này hỏi lại mục vừa xoá
        if (nextPath !== undefined) {
          await navigate(nextPath, {
            state: { notice: `Đã chuyển ${name} vào Thùng rác.` } satisfies NoticeState,
          })
        }
        await refreshEverything()
      }}
    />
  )
}
