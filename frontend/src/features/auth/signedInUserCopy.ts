import { deviceCopies } from '../../storage/deviceCopies'
import type { CurrentUser } from './authApi'

const copyName = 'signed-in-user'
const copySchemaVersion = 1

/**
 * Người đang đăng nhập trên máy này, để mở lại app khi không tới được máy chủ vẫn bán được (mục 4.10, NT21). Có mạng lại
 * thì máy chủ vẫn kiểm tra phiên: phiên đã hết thì API trả 401 và app về M01.
 */
export const signedInUserCopy = {
  load: () => deviceCopies.load<CurrentUser>(copyName, copySchemaVersion),
  save: (user: CurrentUser) => deviceCopies.save(copyName, copySchemaVersion, user),
  remove: () => deviceCopies.remove(copyName),
}
