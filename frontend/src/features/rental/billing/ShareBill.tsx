import { useMutation } from '@tanstack/react-query'
import { shareText, type ShareOutcome } from '../../../shared/shareText'
import { usePropertyScope } from '../properties/usePropertyScope'
import type { BillDetail } from '../rentalApi'
import { useFunds } from '../useRental'
import { billMessageOf } from './billMessage'

const outcomeMessages: Readonly<Record<ShareOutcome, string>> = {
  SHARED: '',
  COPIED: 'Đã chép nội dung hoá đơn. Mở Zalo rồi dán để gửi.',
  DISMISSED: '',
}

/** Gửi hoá đơn cho khách qua Zalo (PF16). Không ghi gì nên khu đang bảo trì vẫn dùng được. */
export function ShareBill({ bill }: { bill: BillDetail }) {
  const { property } = usePropertyScope()
  const funds = useFunds(property.id)
  // Chờ có số tài khoản rồi mới cho bấm: điện thoại chỉ mở bảng chia sẻ ngay lúc bấm, không chờ tải thêm được
  const share = useMutation({
    mutationFn: () => shareText(billMessageOf(bill, property.name, funds.data ?? [])),
  })

  return (
    <div className="bill-share">
      <button
        type="button"
        className="button full-width"
        disabled={funds.data === undefined}
        onClick={() => {
          share.mutate()
        }}
      >
        Chia sẻ hoá đơn
      </button>
      {funds.isError && funds.data === undefined && (
        <p className="form-error" role="alert">
          Chưa tải được số tài khoản nên chưa chia sẻ được.{' '}
          <button
            type="button"
            className="button"
            onClick={() => {
              void funds.refetch()
            }}
          >
            Thử lại
          </button>
        </p>
      )}
      {share.isError && (
        <p className="form-error" role="alert">
          Máy không cho chép nội dung. Thử lại bằng điện thoại.
        </p>
      )}
      <p className="form-success" role="status">
        {share.data && outcomeMessages[share.data]}
      </p>
    </div>
  )
}
