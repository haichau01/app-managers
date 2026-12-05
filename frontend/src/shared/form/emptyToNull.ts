/** Ô không bắt buộc để trống (hoặc chỉ có dấu cách) thì gửi null, để máy chủ lưu NULL (mục 9.3). */
export function emptyToNull(value: string): string | null {
  return value.trim() === '' ? null : value
}
