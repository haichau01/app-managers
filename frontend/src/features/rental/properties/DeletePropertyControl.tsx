import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'

/** PM16, đầu trang: xoá nhà trọ (PF25), cùng mọi số liệu của nhà trọ, chỉ cấp cao nhất và quản trị. */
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
          Xoá <strong>{property.name}</strong> và toàn bộ số liệu: phòng, khách thuê, ảnh CCCD, hợp
          đồng, hoá đơn, sổ quỹ. Báo cáo các tháng cũ cũng mất số của nhà trọ này.{' '}
          {property.occupiedRoomCount > 0 && (
            <strong>Đang có {property.occupiedRoomCount} phòng có người thuê. </strong>
          )}
          Không lấy lại được; cần giữ số liệu thì tải bản sao lưu trước.
        </>
      }
      confirmField={
        <label className="field">
          <span className="field-label">Gõ mã {property.code} để xác nhận</span>
          <input
            className="text-input"
            value={confirmedCode}
            autoComplete="off"
            autoCapitalize="characters"
            onChange={(event) => {
              setConfirmedCode(event.target.value)
            }}
          />
        </label>
      }
      remove={() => rentalApi.deleteProperty(property.id, confirmedCode)}
      errorMessageOf={errorMessageOf}
      onAsk={() => {
        setConfirmedCode('')
      }}
      onDeleted={async () => {
        // Chuyển trang trước: làm mới trước thì trang này hỏi lại nhà trọ vừa xoá
        await navigate(rentalPaths.admin, {
          state: { notice: `Đã xoá ${property.name}.` } satisfies NoticeState,
        })
        await refresh()
      }}
    />
  )
}
