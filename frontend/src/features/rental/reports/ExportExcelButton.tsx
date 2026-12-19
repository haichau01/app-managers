import { useMutation } from '@tanstack/react-query'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import type { DownloadedFile } from '../../../shared/api/httpClient'
import { saveDownloadedFile } from '../../../shared/api/saveDownloadedFile'
import { DownloadIcon } from '../../../shared/icons/DownloadIcon'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'

/** Tải file Excel có cùng số với báo cáo đang xem (PF23). */
export function ExportExcelButton({ getFile }: { getFile: () => Promise<DownloadedFile> }) {
  const isOnline = useOnlineStatus()
  const download = useMutation({ mutationFn: getFile, onSuccess: saveDownloadedFile })

  return (
    <div className="report-export">
      <button
        type="button"
        className="button"
        disabled={!isOnline || download.isPending}
        onClick={() => {
          download.mutate()
        }}
      >
        <DownloadIcon />
        {download.isPending ? 'Đang tạo file...' : 'Xuất Excel'}
      </button>
      {!isOnline && <p className="note">Mất mạng: chưa tải được file.</p>}
      {download.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(download.error)}
        </p>
      )}
    </div>
  )
}
