import { useContext } from 'react'
import { PageHeaderStatusContext } from './PageHeaderStatus'

/** Chỗ ở góc phải thanh đầu trang cho nút trạng thái của khung app (mục 7, sửa ở 1.41); chỉ hiện trên điện thoại. */
export function PageHeaderStatusSlot() {
  const status = useContext(PageHeaderStatusContext)
  return status && <div className="page-header-status">{status}</div>
}
