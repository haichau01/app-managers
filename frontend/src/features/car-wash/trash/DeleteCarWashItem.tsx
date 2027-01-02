import { useNavigate } from 'react-router'
import { DeleteButton } from '../../../shared/trash/DeleteButton'
import { carWashTrashApi, type CarWashTrashKind } from '../../../shared/trash/trashApi'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'

interface DeleteCarWashItemProps {
  kind: CarWashTrashKind
  entityId: number
  label: string
  /** Tên mục trong câu báo thành công. */
  name: string
  /** Danh sách có nhiều nút giống nhau thì đọc kèm tên mục. */
  isInList?: boolean
  className?: string
  /** Trang mở sau khi xoá, tuyệt đối; bỏ trống thì ở lại trang này. */
  nextPath?: string
}

/** Nút xoá của rửa xe (F54): bảng ảnh hưởng, rồi vào Thùng rác. */
export function DeleteCarWashItem({
  kind,
  entityId,
  label,
  name,
  isInList = false,
  className,
  nextPath,
}: DeleteCarWashItemProps) {
  const navigate = useNavigate()
  const refreshEverything = useRefreshEverything()

  return (
    <DeleteButton
      api={carWashTrashApi}
      kind={kind}
      entityId={entityId}
      label={label}
      itemName={isInList ? name : undefined}
      trashPlace="Thêm → Thùng rác"
      className={className}
      onDeleted={async () => {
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
