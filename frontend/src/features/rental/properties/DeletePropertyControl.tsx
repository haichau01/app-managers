import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { ConfirmCodeField } from '../../../shared/ConfirmCodeField'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'

/** PM16, đầu trang: chuyển nhà trọ vào Thùng rác (PF25), chỉ cấp cao nhất và quản trị. */
export function DeletePropertyControl({ propertyId }: { propertyId: number }) {
  const property = useProperties().data?.find((candidate) => candidate.id === propertyId)
  return (
    property && (
      <div className="head-actions">
        <DeleteProperty property={property} />
      </div>
    )
  )
}

function DeleteProperty({ property }: { property: PropertySummary }) {
  const navigate = useNavigate()
  const refresh = useRefreshRental()
  const [confirmedCode, setConfirmedCode] = useState('')

  return (
    <DeleteWithConfirm
      buttonLabel="Xoá nhà trọ"
      question={
        <>
          Xoá <strong>{property.name}</strong>? Nhà trọ và mọi số liệu của nó biến khỏi app, kể cả
          báo cáo các tháng cũ.{' '}
          {property.occupiedRoomCount > 0 && (
            <strong>Đang có {property.occupiedRoomCount} phòng có người thuê. </strong>
          )}
          Khôi phục được trong 30 ngày ở Tất cả nhà trọ → Thùng rác, sau đó tự xoá hẳn.
        </>
      }
      confirmField={
        <ConfirmCodeField code={property.code} value={confirmedCode} onChange={setConfirmedCode} />
      }
      remove={() => rentalApi.deleteProperty(property.id, confirmedCode)}
      errorMessageOf={errorMessageOf}
      onAsk={() => {
        setConfirmedCode('')
      }}
      onDeleted={async () => {
        // Chuyển trang trước: làm mới trước thì trang này hỏi lại nhà trọ vừa xoá
        await navigate(rentalPaths.admin, {
          state: { notice: `Đã chuyển ${property.name} vào Thùng rác.` } satisfies NoticeState,
        })
        await refresh()
      }}
    />
  )
}
