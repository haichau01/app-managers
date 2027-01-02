import type { ReactNode } from 'react'
import { formatDateTime } from '../../../shared/format/dateTime'
import { PageHeader, type PageBack } from '../../../shared/PageHeader'
import { PropertyPicker } from './PropertyPicker'
import { usePropertyScope } from './usePropertyScope'

interface PropertyPageHeaderProps {
  title?: string
  back?: PageBack
  /** Tóm tắt của trang, ví dụ "12 phòng". */
  summary?: string
  /** Phần tóm tắt chỉ đủ chỗ ở máy tính, nối sau `summary`. */
  wideSummary?: string
  /** Thay cho tên khu và tóm tắt, ví dụ "Phòng 101 · Khu A". */
  note?: ReactNode
  actions?: ReactNode
  /** Xem {@link PageHeader}. */
  actionRow?: ReactNode
}

/** Đầu mọi trang của một khu. Máy tính đã có tên khu ở menu ngang nên chỉ điện thoại hiện tên khu ở đây. */
export function PropertyPageHeader({
  title,
  back,
  summary,
  wideSummary,
  note,
  actions,
  actionRow,
}: PropertyPageHeaderProps) {
  const { property } = usePropertyScope()

  return (
    <>
      <PageHeader
        title={title}
        back={back}
        actions={actions}
        actionRow={actionRow}
        note={
          note ?? (
            <>
              <span className="narrow-only">{property.name}</span>
              {summary && (
                <>
                  <span className="narrow-only"> · </span>
                  {summary}
                  <span className="wide-only">{wideSummary}</span>
                </>
              )}
            </>
          )
        }
      />
      <PropertyNotices />
    </>
  )
}

/** Ô đổi khu ở điện thoại và câu báo khu đang bảo trì (mục 17.2). */
export function PropertyNotices() {
  const { property, canWrite } = usePropertyScope()

  return (
    <>
      <div className="narrow-only">
        <PropertyPicker id="page-property" />
      </div>
      {property.underMaintenanceSince !== null && (
        <p className="rental-warning">
          Nhà trọ đang bảo trì từ {formatDateTime(property.underMaintenanceSince)}
          {!canWrite && '. Chỉ xem được, liên hệ quản trị.'}
        </p>
      )}
    </>
  )
}
