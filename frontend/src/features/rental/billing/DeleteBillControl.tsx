import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type BillDetail } from '../rentalApi'
import { bareRoomCode } from '../rentalLabels'
import { rentalPaths } from '../rentalPaths'
import { useRefreshRental } from '../useRental'

/** PM10: chuyển hoá đơn vào Thùng rác (PF26), chỉ cấp cao nhất và quản trị. */
export function DeleteBillControl({ bill }: { bill: BillDetail }) {
  const { property } = usePropertyScope()
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [confirmedCode, setConfirmedCode] = useState('')

  return (
    <DeleteWithConfirm
      buttonLabel="Xoá hoá đơn"
      question={
        <>
          Xoá <strong>{bill.code}</strong> phòng {bareRoomCode(bill.roomCode)}? Doanh thu, nợ và mọi
          phiếu thu của hoá đơn bị trừ khỏi sổ quỹ, báo cáo ở đúng ngày đã ghi. Khôi phục được trong
          30 ngày ở Tất cả nhà trọ → Thùng rác.
        </>
      }
      confirmField={
        <ConfirmCodeField code={bill.code} value={confirmedCode} onChange={setConfirmedCode} />
      }
      remove={() => rentalApi.deleteBill(property.id, bill.id, confirmedCode)}
      errorMessageOf={errorMessageOf}
      onAsk={() => {
        setConfirmedCode('')
      }}
      onDeleted={async () => {
        // Chuyển trang trước: làm mới trước thì trang này hỏi lại hoá đơn vừa xoá
        await navigate(rentalPaths.bills(property.id, bill.period), {
          state: { notice: `Đã chuyển ${bill.code} vào Thùng rác.` } satisfies NoticeState,
        })
        await refresh()
      }}
    />
  )
}
