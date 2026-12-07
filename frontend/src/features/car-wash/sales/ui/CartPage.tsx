import { BackLink } from '../../../../shared/BackLink'
import { PageHeading } from '../../../../shared/PageHeading'
import { CartPanel } from './CartPanel'
import { DeviceSaveWarning } from './DeviceSaveWarning'
import { useDraftOrder } from './useDraftOrder'
import { useLineEditing } from './useLineEditing'
import './sales.css'

/** M04 trên điện thoại: trang riêng; máy tính dùng cột phải của M03. */
export function CartPage() {
  const { draft } = useDraftOrder()
  const lineEditing = useLineEditing()

  if (draft === null) {
    return <p className="screen-state">Đang mở đơn...</p>
  }
  return (
    <div className="cart-page">
      <BackLink to=".." label="Thêm hàng" />
      {/* Mắt chỉ thấy một tiêu đề là tên đơn trong khung giỏ; Giỏ hàng chỉ cho trình đọc màn hình (C7) */}
      <PageHeading title="Giỏ hàng" className="visually-hidden" />
      <DeviceSaveWarning />
      <CartPanel draft={draft} onEditLine={lineEditing.openLine} showAddMore />
      {lineEditing.sheets}
    </div>
  )
}
