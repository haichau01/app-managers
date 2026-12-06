import { Link } from 'react-router'

interface BackLinkProps {
  /** Đường dẫn trang cha; tương đối thì tính theo đường dẫn, ví dụ ".." là lên một cấp. */
  to: string
  /** Tên trang cha, để người dùng biết bấm sẽ về đâu. */
  label: string
}

/** Nút quay lại trang cha, vùng bấm 48 px (8.3). Dấu ‹ chỉ để nhìn, trình đọc màn hình không đọc. */
export function BackLink({ to, label }: BackLinkProps) {
  return (
    <Link className="back-link" to={to} relative="path">
      <span className="back-link-arrow" aria-hidden="true">
        ‹
      </span>
      {label}
    </Link>
  )
}
