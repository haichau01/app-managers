import { isResultUncertain } from '../../shared/api/sendUntilKnown'
import { backupApi, type BackupImportRequest } from './backupApi'

const askAgainDelayMs = 3_000

/** Mất kết nối giữa chừng, và máy chủ trả lời là chưa nạp gì. */
export class NotImportedError extends Error {
  constructor() {
    super('Chưa nạp bản sao lưu')
    this.name = 'NotImportedError'
  }
}

/**
 * Nạp và chờ tới khi biết chắc kết quả (M26). Mất kết nối thì chỉ hỏi lại máy chủ theo mã lần nạp, hỏi tới khi có mạng,
 * không bao giờ tự gửi file nạp lần nữa.
 */
export async function importBackupUntilKnown(
  request: Omit<BackupImportRequest, 'importId'>,
  file: File,
  onCheckingResult: () => void,
): Promise<void> {
  const importId = crypto.randomUUID()
  try {
    await backupApi.import({ ...request, importId }, file)
    return
  } catch (error) {
    if (!isResultUncertain(error)) {
      throw error
    }
  }

  onCheckingResult()
  for (;;) {
    const status = await askStatus(importId)
    if (status === 'SUCCEEDED') {
      return
    }
    if (status === 'NOT_IMPORTED') {
      throw new NotImportedError()
    }
    await new Promise((resolve) => setTimeout(resolve, askAgainDelayMs))
  }
}

/** Null khi vẫn chưa hỏi được máy chủ. */
async function askStatus(importId: string) {
  try {
    return (await backupApi.findImportStatus(importId)).status
  } catch (error) {
    if (!isResultUncertain(error)) {
      throw error
    }
    return null
  }
}
