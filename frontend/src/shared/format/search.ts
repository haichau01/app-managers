/** Viết thường, bỏ dấu, "đ" thành "d", như `ten_khong_dau` của máy chủ (mục 9.3), để gõ "nhot" tìm được "Nhớt". */
export function toUnaccentedLowercase(text: string): string {
  return text.normalize('NFD').replace(/\p{M}/gu, '').replace(/[đĐ]/g, 'd').toLowerCase().trim()
}

/** Một trong các chữ có chứa phần đang tìm không; ô tìm trống thì chữ nào cũng khớp. */
export function matchesSearch(search: string, ...texts: readonly (string | null)[]): boolean {
  const searched = toUnaccentedLowercase(search)
  return texts.some((text) => text !== null && toUnaccentedLowercase(text).includes(searched))
}
