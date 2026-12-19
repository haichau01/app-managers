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

/** Kết quả so một phần của file với hệ thống (mục 4.11). */
export type BackupOutcome = 'FILE_NEWER' | 'UP_TO_DATE' | 'DIVERGED' | 'UNUSABLE'

export interface RecordGroupComparison {
  readonly name: string
  readonly added: number
  readonly updated: number
  readonly onlyInSystem: number
  readonly onlyInFile: number
  readonly systemCodes: readonly string[]
  readonly fileCodes: readonly string[]
}

export interface ModuleComparison {
  readonly module: BackupModule
  readonly outcome: BackupOutcome
  readonly unusableReason: string | null
  readonly systemDataUntil: string | null
  readonly groups: readonly RecordGroupComparison[]
  readonly addedAccounts: readonly string[]
  readonly changedAccounts: readonly string[]
  readonly mismatchedUsernames: readonly string[]
}

export interface BackupComparison {
  readonly shopName: string
  readonly fileCreatedAt: string
  readonly modules: readonly ModuleComparison[]
}

interface BackupFilePasswords {
  readonly currentPassword: string
  readonly filePassword: string
}

export interface BackupImportRequest extends BackupFilePasswords {
  readonly importId: string
  readonly modules: readonly BackupModule[]
  readonly shopName: string
}

export interface BackupImportStatus {
  readonly status: 'RUNNING' | 'SUCCEEDED' | 'NOT_IMPORTED'
}

export const backupQueryKeys = { lastDownloads: ['backups', 'last-downloads'] } as const

/** API sao lưu (F50, F51). Chỉ cấp cao nhất. */
export const backupApi = {
  listLastDownloads(signal?: AbortSignal): Promise<readonly LastBackupDownload[]> {
    return httpClient.get<readonly LastBackupDownload[]>('/api/backups/last-downloads', signal)
  },

  download(request: BackupDownloadRequest): Promise<DownloadedFile> {
    return httpClient.postForFile('/api/backups/download', request)
  },

  compare(passwords: BackupFilePasswords, file: File): Promise<BackupComparison> {
    return httpClient.postWithFile<BackupComparison>('/api/backups/compare', passwords, file)
  },

  import(request: BackupImportRequest, file: File): Promise<void> {
    return httpClient.postWithFile('/api/backups/import', request, file)
  },

  /** Hỏi được cả khi phiên đã hết, vì nạp rửa xe xong là mọi phiên kết thúc. */
  findImportStatus(importId: string): Promise<BackupImportStatus> {
    return httpClient.get<BackupImportStatus>(`/api/backups/imports/${importId}`)
  },
}
