/**
 * Chữ cái đầu của tên, viết hoa, cho hình tròn ở nút tài khoản (mục 3.2). Ví dụ "đức" → "Đ".
 * Chuẩn hoá NFC trước, để chữ có dấu gõ kiểu tổ hợp (chữ gốc + dấu rời) vẫn lấy đủ cả dấu.
 */
export function nameInitial(firstName: string): string {
  const [firstCharacter = ''] = Array.from(firstName.normalize('NFC').trim())
  return firstCharacter.toLocaleUpperCase('vi')
}
