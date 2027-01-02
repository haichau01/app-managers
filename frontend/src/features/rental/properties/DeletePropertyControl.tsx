import { ImpactSheet } from '../../../shared/trash/ImpactSheet'
import { useRefreshEverything } from '../../../shared/trash/useRefreshEverything'
import { useState } from 'react'
import { useNavigate } from 'react-router'
import type { NoticeState } from '../../../shared/useNoticeFromPreviousPage'
import { rentalApi, type PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { useProperties } from '../useRental'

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
  const refreshEverything = useRefreshEverything()
  const [isOpen, setIsOpen] = useState(false)
  const close = () => {
    setIsOpen(false)
  }

  return (
    <>
      <button
        type="button"
        className="button button-danger"
        onClick={() => {
          setIsOpen(true)
        }}
      >
        Xoá nhà trọ
      </button>
      {isOpen && (
        <ImpactSheet
          title={`Xoá nhà trọ ${property.name}`}
          confirmLabel="Xoá nhà trọ"
          loadImpact={(signal) => rentalApi.getPropertyDeletionImpact(property.id, signal)}
          confirm={(_, confirmedCode) => rentalApi.deleteProperty(property.id, confirmedCode)}
          note="Nhà trọ và mọi số liệu biến khỏi app, kể cả báo cáo các tháng cũ. Khôi phục được trong 30 ngày ở Tất cả nhà trọ → Thùng rác. Hết hạn thì mất hẳn."
          onClose={close}
          onDone={async () => {
            close()
            // Chuyển trang trước: làm mới trước thì trang này hỏi lại nhà trọ vừa xoá
            await navigate(rentalPaths.admin, {
              state: { notice: `Đã chuyển ${property.name} vào Thùng rác.` } satisfies NoticeState,
            })
            await refreshEverything()
          }}
        />
      )}
    </>
  )
}
