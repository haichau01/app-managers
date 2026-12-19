import { httpClient, type DownloadedFile } from '../../shared/api/httpClient'

/** Phần tải riêng được của bản sao lưu, cùng giá trị với API (mục 4.11). */
export type BackupModule = 'car-wash' | 'rental'

/** Lần tải gần nhất của một phần; null khi chưa tải lần nào. */
export interface LastBackupDownload {
  readonly module: BackupModule
  readonly downloadedAt: string | null
  readonly downloadedBy: string | null
}

export interface BackupDownloadRequest {
  readonly modules: readonly BackupModule[]
  readonly currentPassword: string
  readonly filePassword: string
}

export const backupQueryKeys = { lastDownloads: ['backups', 'last-downloads'] } as const

/** API sao lưu (F50). Chỉ cấp cao nhất. */
export const backupApi = {
  listLastDownloads(signal?: AbortSignal): Promise<readonly LastBackupDownload[]> {
    return httpClient.get<readonly LastBackupDownload[]>('/api/backups/last-downloads', signal)
  },

  download(request: BackupDownloadRequest): Promise<DownloadedFile> {
    return httpClient.postForFile('/api/backups/download', request)
  },
}
