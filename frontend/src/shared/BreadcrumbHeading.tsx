import { Link } from 'react-router'
import { PageHeading } from './PageHeading'

interface BreadcrumbHeadingProps {
  /** Đường dẫn trang cha; tương đối thì tính theo đường dẫn, ví dụ ".." là lên một cấp. */
  to: string
  /** Tên trang cha, bấm vào để quay lại. */
  parentLabel: string
  /** Tên trang này. Bỏ trống khi đang tải hoặc lỗi: chỉ hiện tên trang cha để vẫn quay lại được. */
  title?: string
}

/** Tiêu đề dạng "Trang cha › Trang này" như chi tiết khách hàng (M22), thay cho nút quay lại riêng. */
export function BreadcrumbHeading({ to, parentLabel, title }: BreadcrumbHeadingProps) {
  return (
    <div className="breadcrumb-heading">
      <Link className="breadcrumb-link" to={to} relative="path">
        {parentLabel}
      </Link>
      {title !== undefined && (
        <>
          <span className="breadcrumb-separator" aria-hidden="true">
            ›
          </span>
          <PageHeading title={title} />
        </>
      )}
    </div>
  )
}
