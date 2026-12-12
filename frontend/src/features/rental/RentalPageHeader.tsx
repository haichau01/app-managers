import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { PageHeading } from '../../shared/PageHeading'

export interface PageBack {
  /** Tương đối thì tính theo đường dẫn, ví dụ ".." là lên một cấp. */
  readonly to: string
  /** Tên trang cha. */
  readonly label: string
}

interface RentalPageHeaderProps {
  /** Bỏ trống khi đang tải hoặc lỗi: vẫn quay lại được trang cha. */
  title?: string
  back?: PageBack
  note?: ReactNode
  /** Nút của trang, nằm bên phải tiêu đề. */
  actions?: ReactNode
}

/** Đầu trang phòng trọ: điện thoại là thanh trắng có mũi tên quay lại; máy tính là đường dẫn, tiêu đề và nút bên phải. */
export function RentalPageHeader({ title, back, note, actions }: RentalPageHeaderProps) {
  return (
    <header className="rental-header">
      {back && (
        <Link className="rental-back" to={back.to} relative="path">
          <span className="rental-back-label">{back.label}</span>
        </Link>
      )}
      <div className="rental-header-text">
        {title !== undefined && <PageHeading title={title} />}
        {note && <p className="note">{note}</p>}
      </div>
      {actions && <div className="rental-header-actions">{actions}</div>}
    </header>
  )
}
