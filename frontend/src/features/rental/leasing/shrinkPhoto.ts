// Đủ đọc rõ chữ trên CCCD mà vẫn dưới 2 MB máy chủ nhận (mục 17.8)
const maxSidePixels = 1600
const jpegQuality = 0.85

/** Thu nhỏ ảnh chụp trước khi gửi, ra JPEG. Không phải ảnh, hoặc máy không đọc được kiểu ảnh đó, thì ném lỗi. */
export async function shrinkPhoto(file: File): Promise<Blob> {
  const image = await createImageBitmap(file)
  const scale = Math.min(1, maxSidePixels / Math.max(image.width, image.height))
  const canvas = document.createElement('canvas')
  canvas.width = Math.round(image.width * scale)
  canvas.height = Math.round(image.height * scale)
  canvas.getContext('2d')?.drawImage(image, 0, 0, canvas.width, canvas.height)
  image.close()
  return new Promise((resolve, reject) => {
    canvas.toBlob(
      (blob) => {
        if (blob === null) {
          reject(new Error('Trình duyệt không xuất được ảnh'))
        } else {
          resolve(blob)
        }
      },
      'image/jpeg',
      jpegQuality,
    )
  })
}
