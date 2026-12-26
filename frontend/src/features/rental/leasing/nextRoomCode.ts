const maxRoomCodeLength = 20

/** Mã gợi ý khi nhân đôi phòng: tăng số ở cuối, "Phòng 4" thành "Phòng 5", "A09" thành "A10"; không có số thì thêm 2. */
export function nextRoomCode(code: string): string {
  const match = /^(.*?)(\d+)$/.exec(code)
  if (match === null) {
    return `${code} 2`.slice(0, maxRoomCodeLength)
  }
  const [, prefix = '', digits = ''] = match
  return `${prefix}${String(Number(digits) + 1).padStart(digits.length, '0')}`
}
