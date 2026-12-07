/**
 * Trạng thái của một màn đọc dữ liệu (mục 7.0). Thiếu trạng thái nào thì ScreenStateView báo lỗi biên dịch.
 * "Đang gửi" là trạng thái của nút ghi, không phải của màn (mục 4 thiết kế source base).
 */
export type ScreenState<TData> =
  | { readonly kind: 'loading' }
  | { readonly kind: 'empty' }
  | { readonly kind: 'error'; readonly error: unknown }
  | { readonly kind: 'offline' }
  | { readonly kind: 'forbidden' }
  | {
      readonly kind: 'ready'
      readonly data: TData
      /** Lần tải lại vừa lỗi nên đang hiện dữ liệu cũ: giờ lấy được dữ liệu, dạng ISO (mục 7.0 "Cập nhật lúc"). */
      readonly staleSince?: string
    }
