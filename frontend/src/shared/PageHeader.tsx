import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { PageHeaderStatusSlot } from './PageHeaderStatusSlot'
import { PageHeading } from './PageHeading'
import './PageHeader.css'

export interface PageBack {
  /** Tương đối thì tính theo đường dẫn, ví dụ ".." là lên một cấp. */
  readonly to: string
  /** Tên trang cha. */
  readonly label: string
  /** Trang cha chỉ có trên điện thoại, như trang Thêm: máy tính đã có menu ngang nên ẩn. */
  readonly isPhoneOnly?: boolean
}

interface PageHeaderProps {
  /** Bỏ trống khi đang tải hoặc lỗi: vẫn quay lại được trang cha. */
  title?: string
  back?: PageBack
  note?: ReactNode
  /** Nút của trang, nằm bên phải tiêu đề. */
  actions?: ReactNode
}

/** Đầu trang (rửa xe và phòng trọ): điện thoại là thanh trắng có mũi tên quay lại; máy tính là đường dẫn, tiêu đề và nút bên phải. */
export function PageHeader({ title, back, note, actions }: PageHeaderProps) {
  return (
    <header className="page-header">
      {back && (
        <Link
          className={back.isPhoneOnly ? 'page-back narrow-only' : 'page-back'}
          to={back.to}
          relative="path"
        >
          <span className="page-back-label">{back.label}</span>
        </Link>
      )}
      <div className="page-header-text">
        {title !== undefined && <PageHeading title={title} />}
        {note && <p className="note">{note}</p>}
      </div>
      {actions && <div className="page-header-actions">{actions}</div>}
      <PageHeaderStatusSlot />
    </header>
  )
}
