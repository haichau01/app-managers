/**
 * Nạp lại cả trang ở đường dẫn này: bỏ mọi dữ liệu đang giữ trong bộ nhớ của React.
 * Tách riêng để test thay được, vì jsdom không chuyển trang thật.
 */
export function reloadPageAt(path: string): void {
  window.location.replace(path)
}
