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
      <PageHeading title="Giỏ hàng" />
      <DeviceSaveWarning />
      <CartPanel draft={draft} onEditLine={lineEditing.openLine} showAddMore />
      {lineEditing.sheets}
    </div>
  )
}
