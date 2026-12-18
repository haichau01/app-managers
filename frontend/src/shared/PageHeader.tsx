import { useContext, type ReactNode } from 'react'
import { Link } from 'react-router'
import { PageHeaderStatusContext } from './PageHeaderStatus'
import { PageHeading } from './PageHeading'
import './PageHeader.css'

export interface PageBack {
  /** Tương đối thì tính theo đường dẫn, ví dụ ".." là lên một cấp. */
  readonly to: string
  /** Tên trang cha. */
  readonly label: string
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
  const status = useContext(PageHeaderStatusContext)
  return (
    <header className="page-header">
      {back && (
        <Link className="page-back" to={back.to} relative="path">
          <span className="page-back-label">{back.label}</span>
        </Link>
      )}
      <div className="page-header-text">
        {title !== undefined && <PageHeading title={title} />}
        {note && <p className="note">{note}</p>}
      </div>
      {actions && <div className="page-header-actions">{actions}</div>}
      {status && <div className="page-header-status">{status}</div>}
    </header>
  )
}
