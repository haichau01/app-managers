// Mã cài đặt app trên máy này (mục 9.3, thiet_bi.ma_cai_dat): máy chủ dùng để nhận ra thiết bị khi đăng nhập.
// Giữ qua đăng xuất (máy chủ chỉ xoá bộ nhớ đệm, không xoá storage) để máy không bị đếm thành thiết bị mới
const storageKey = 'app-managers.installation-id'

const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i

/** Mã cài đặt của máy này; lần đầu thì tạo UUID mới. Giá trị lưu bị hỏng thì tạo lại. */
export function getInstallationId(): string {
  const saved = localStorage.getItem(storageKey)
  if (saved !== null && uuidPattern.test(saved)) {
    return saved
  }

  const created = crypto.randomUUID()
  localStorage.setItem(storageKey, created)
  return created
}
