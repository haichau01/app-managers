/** Điện thoại, máy tính bảng: có bảng chia sẻ để gửi sang app khác. */
export function isTouchScreen(): boolean {
  return window.matchMedia('(pointer: coarse)').matches
}
