import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { usersApi } from './usersApi'

interface DeleteUserControlProps {
  userId: number
  username: string
  fullName: string
  /** Trang mở sau khi xoá. */
  nextPath: string
  trashPlace: string
}

/** Xoá tài khoản của tiệm hoặc quản lý nhà trọ (F54, PF26), chỉ cấp cao nhất và quản trị. */
export function DeleteUserControl({
  userId,
  username,
  fullName,
  nextPath,
  trashPlace,
}: DeleteUserControlProps) {
  const navigate = useNavigate()
  const refreshEverything = useRefreshEverything()
  const [confirmedName, setConfirmedName] = useState('')

  return (
    <DeleteWithConfirm
      buttonLabel="Xoá tài khoản"
      question={
        <>
          Xoá tài khoản của <strong>{fullName}</strong>? Người này bị đăng xuất khỏi mọi máy ngay và
          không đăng nhập được nữa. Đơn, phiếu đã tạo giữ nguyên, vẫn ghi họ tên. Khôi phục được
          trong 30 ngày ở {trashPlace}. Hết hạn thì mất hẳn.
        </>
      }
      confirmField={
        <ConfirmCodeField code={username} value={confirmedName} onChange={setConfirmedName} />
      }
      remove={() => usersApi.remove(userId, confirmedName)}
      errorMessageOf={errorMessageOf}
      onAsk={() => {
        setConfirmedName('')
      }}
      onDeleted={async () => {
        await navigate(nextPath, {
          state: { notice: `Đã chuyển tài khoản ${username} vào Thùng rác.` } satisfies NoticeState,
        })
        await refreshEverything()
      }}
    />
  )
}
