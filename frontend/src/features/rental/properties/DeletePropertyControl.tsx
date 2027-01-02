import { useState } from 'react'
import { useNavigate } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { DeleteWithConfirm } from '../../../shared/DeleteWithConfirm'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useProperties, useRefreshRental } from '../useRental'

/** PM16, đầu trang: xoá nhà trọ (PF25), chỉ cấp cao nhất và quản trị. Chưa có dữ liệu thì xoá hẳn, có rồi thì xoá mềm. */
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
        property.hasData ? (
          <>
            Xoá <strong>{property.name}</strong>? Không lấy lại được. Nhà trọ sẽ ẩn khỏi app; hoá
            đơn, báo cáo cũ và ảnh CCCD vẫn giữ. Muốn xoá ảnh CCCD thì vào mục Khách cũ trước.
          </>
        ) : (
          <>
            Xoá <strong>{property.name}</strong>? Nhà trọ chưa có dữ liệu nên sẽ xoá hoàn toàn,
            không lấy lại được.
          </>
        )
      }
      confirmField={
        property.hasData && (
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
        )
      }
      remove={() =>
        property.hasData
          ? rentalApi.softDeleteProperty(property.id, confirmedCode)
          : rentalApi.deleteProperty(property.id)
      }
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
