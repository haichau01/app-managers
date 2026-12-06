import { useDraftOrder } from './useDraftOrder'

/** F38: đơn không giữ được trên máy thì nói rõ, để người bán Lưu tạm hoặc thanh toán trước khi đóng app. */
export function DeviceSaveWarning() {
  const { isDeviceSaveFailing } = useDraftOrder()
  if (!isDeviceSaveFailing) {
    return null
  }
  return (
    <p className="checkout-warning" role="alert">
      Không lưu được đơn trên máy này. Đóng app là mất đơn: hãy Lưu tạm hoặc thanh toán trước.
    </p>
  )
}
