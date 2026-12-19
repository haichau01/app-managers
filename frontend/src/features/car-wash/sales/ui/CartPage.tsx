import { Navigate } from 'react-router'
import { PageHeader } from '../../../../shared/PageHeader'
import { CartPanel } from './CartPanel'
import { DeviceSaveWarning } from './DeviceSaveWarning'
import { orderTitleOf } from './orderTitle'
import { useDraftOrder } from './useDraftOrder'
import { useLineEditing } from './useLineEditing'
import './sales.css'

// Cùng mốc với sales.css: từ đây M03 có cột giỏ hàng bên phải
const cartColumnMediaQuery = '(min-width: 48rem)'

/** M04 trên điện thoại: trang riêng; máy tính dùng cột phải của M03. */
export function CartPage() {
  const { draft } = useDraftOrder()
  const lineEditing = useLineEditing()

  // Màn rộng: giỏ hàng là cột phải của M03, mở riêng thì trang trống một nửa (M04, mục Máy tính)
  if (window.matchMedia(cartColumnMediaQuery).matches) {
    return <Navigate to=".." relative="path" replace />
  }
  if (draft === null) {
    return <p className="screen-state">Đang mở đơn...</p>
  }
  return (
    <div className="cart-page">
      <PageHeader title={orderTitleOf(draft)} back={{ to: '..', label: 'Chọn thêm hàng' }} />
      <DeviceSaveWarning />
      <CartPanel draft={draft} onEditLine={lineEditing.openLine} showAddMore />
      {lineEditing.sheets}
    </div>
  )
}
