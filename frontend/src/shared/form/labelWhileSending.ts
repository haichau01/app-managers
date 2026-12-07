/** Mục 7.0 "Đang gửi": nút đang gửi đổi chữ thành "Đang lưu...", gửi xong trở lại chữ cũ. */
export function labelWhileSending(isSending: boolean, label: string): string {
  return isSending ? 'Đang lưu...' : label
}
