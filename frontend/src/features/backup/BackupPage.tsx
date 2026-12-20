import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { Link } from 'react-router'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { saveDownloadedFile } from '../../shared/api/saveDownloadedFile'
import { RequiredField } from '../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../shared/form/useFieldErrors'
import { formatDateTime } from '../../shared/format/dateTime'
import { backToMore } from '../../shared/morePage'
import { PageHeader } from '../../shared/PageHeader'
import { queryScreenState } from '../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../shared/screen-state/ScreenStateView'
import { PasswordInput } from '../auth/PasswordInput'
import {
  backupApi,
  backupQueryKeys,
  type BackupDownloadRequest,
  type BackupModule,
  type LastBackupDownload,
} from './backupApi'
import { moduleLabels, reminderOf, useLastBackupDownloads } from './backupReminder'
import './backup.css'

type PasswordField = 'currentPassword' | 'filePassword' | 'confirmPassword'
type Passwords = Readonly<Record<PasswordField, string>>

const fieldOrder: readonly PasswordField[] = ['currentPassword', 'filePassword', 'confirmPassword']
const emptyPasswords: Passwords = { currentPassword: '', filePassword: '', confirmPassword: '' }

// Cùng mức máy chủ kiểm tra (INVALID_BACKUP_PASSWORD); báo sớm để không phải gõ lại cả ba ô
const minFilePasswordLength = 12

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md)
const fieldErrorByCode: Readonly<Record<string, { field: PasswordField; message: string }>> = {
  CURRENT_PASSWORD_WRONG: { field: 'currentPassword', message: 'Mật khẩu đăng nhập không đúng' },
  INVALID_BACKUP_PASSWORD: { field: 'filePassword', message: 'Mật khẩu file từ 12 đến 128 ký tự' },
}

/** M26: cấp cao nhất tải bản sao lưu về máy (F50, mục 4.11). */
export function BackupPage() {
  const query = useLastBackupDownloads()

  return (
    <div className="backup-page">
      <PageHeader title="Sao lưu dữ liệu" back={backToMore} />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(downloads) => <DownloadForm downloads={downloads} />}
      </ScreenStateView>
      {/* Ngoài phần tải: không đọc được lần tải gần nhất vẫn nạp được, vì lúc cần nạp thường là lúc có sự cố */}
      <Link className="backup-import-link" to="import">
        <strong>Nạp từ file</strong>
        <span className="note">Chỉ dùng khi có sự cố, cần lấy lại dữ liệu</span>
      </Link>
    </div>
  )
}

function DownloadForm({ downloads }: { downloads: readonly LastBackupDownload[] }) {
  const queryClient = useQueryClient()
  // null là cả hai, chọn sẵn (M26)
  const [chosenModule, setChosenModule] = useState<BackupModule | null>(null)
  const [passwords, setPasswords] = useState(emptyPasswords)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')
  const [notice, setNotice] = useState('')

  const download = useMutation({
    mutationFn: async (request: BackupDownloadRequest) => {
      await saveDownloadedFile(await backupApi.download(request))
    },
    onSuccess: async () => {
      setPasswords(emptyPasswords)
      setNotice('Đã tải xong. Cất mật khẩu file ở nơi khác với máy chứa file.')
      await queryClient.invalidateQueries({ queryKey: backupQueryKeys.lastDownloads })
    },
  })

  // Gắn vào mutate, không vào useMutation: lúc này ô đã mở khoá lại thì mới đưa con trỏ về ô sai được
  function showError(error: Error) {
    const fieldError = error instanceof ApiError ? fieldErrorByCode[error.code] : undefined
    if (fieldError) {
      showFieldErrors({ [fieldError.field]: fieldError.message })
      return
    }
    setFormError(errorMessageOf(error))
  }

  function handleSubmit(event: SubmitEvent<HTMLFormElement>) {
    event.preventDefault()
    setFormError('')
    setNotice('')
    const errors = validate(passwords)
    showFieldErrors(errors)
    if (Object.keys(errors).length > 0) {
      return
    }

    download.mutate(
      {
        modules: chosenModule === null ? downloads.map(({ module }) => module) : [chosenModule],
        currentPassword: passwords.currentPassword,
        filePassword: passwords.filePassword,
      },
      { onError: showError },
    )
  }

  function renderPassword(field: PasswordField, label: string, hint?: string) {
    const id = `backup-${field}`
    return (
      <RequiredField id={id} label={label} hint={hint} error={fieldErrors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRef(field)}
            id={id}
            value={passwords[field]}
            onChange={(value) => {
              setPasswords((current) => ({ ...current, [field]: value }))
            }}
            autoComplete={field === 'currentPassword' ? 'current-password' : 'new-password'}
            describedBy={describedBy}
            isInvalid={fieldErrors[field] !== undefined}
          />
        )}
      </RequiredField>
    )
  }

  const hasTenantDocuments = chosenModule !== 'car-wash'

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <BackupReminders downloads={downloads} />
      {/* Đang tải thì không đổi lựa chọn: file đang về là của lựa chọn lúc bấm */}
      <fieldset className="backup-fieldset" disabled={download.isPending}>
        <legend className="section-label">Tải về máy này</legend>
        <div className="backup-choices">
          <ModuleChoice
            label="Cả hai"
            note="Một file, một mật khẩu"
            isChecked={chosenModule === null}
            onChoose={() => {
              setChosenModule(null)
            }}
          />
          {downloads.map((last) => (
            <ModuleChoice
              key={last.module}
              label={moduleLabels[last.module]}
              note={lastDownloadNote(last)}
              isChecked={chosenModule === last.module}
              onChoose={() => {
                setChosenModule(last.module)
              }}
            />
          ))}
        </div>
        <div className="backup-passwords">
          {renderPassword('currentPassword', 'Mật khẩu đăng nhập')}
          {renderPassword(
            'filePassword',
            'Đặt mật khẩu cho file',
            `Từ ${String(minFilePasswordLength)} ký tự. Quên mật khẩu này thì không ai mở được file. Cất mật khẩu ở nơi khác với máy chứa file.`,
          )}
          {renderPassword('confirmPassword', 'Gõ lại mật khẩu file')}
        </div>
      </fieldset>
      <p className="note">
        File có thông tin khách hàng{hasTenantDocuments && ' và ảnh CCCD của khách thuê'}. Nên tải
        bằng máy tính.
      </p>
      {/* Luôn có trong trang để trình đọc màn hình đọc câu mới */}
      <p className="form-error" role="alert">
        {formError}
      </p>
      <p className={download.isPending ? 'note' : 'form-success'} role="status">
        {download.isPending
          ? 'Đang tạo và tải file, có thể mất vài phút. Đừng đóng trang này.'
          : notice}
      </p>
      <button type="submit" className="button-primary full-width" disabled={download.isPending}>
        {download.isPending ? 'Đang tải…' : 'Tải bản sao lưu'}
      </button>
    </form>
  )
}

/** Dải vàng: phần nào đã quá 7 ngày hoặc chưa tải lần nào (F50). */
function BackupReminders({ downloads }: { downloads: readonly LastBackupDownload[] }) {
  if (downloads.every((download) => download.downloadedAt === null)) {
    return <p className="backup-reminder">Chưa có bản sao lưu nào được tải về.</p>
  }
  const now = new Date()
  return downloads.map((download) => {
    const reminder = reminderOf(download, now)
    return (
      reminder !== null && (
        <p key={download.module} className="backup-reminder">
          <strong>{moduleLabels[download.module]}:</strong> {reminder}.
        </p>
      )
    )
  })
}

function ModuleChoice({
  label,
  note,
  isChecked,
  onChoose,
}: {
  label: string
  note: string
  isChecked: boolean
  onChoose: () => void
}) {
  return (
    <label className="backup-choice">
      <input type="radio" name="backup-module" checked={isChecked} onChange={onChoose} />
      <span>
        <strong>{label}</strong>
        <span className="note">{note}</span>
      </span>
    </label>
  )
}

function lastDownloadNote({ downloadedAt, downloadedBy }: LastBackupDownload): string {
  if (downloadedAt === null) {
    return 'Chưa tải lần nào'
  }
  const at = `Tải gần nhất ${formatDateTime(downloadedAt)}`
  return downloadedBy === null ? at : `${at}, ${downloadedBy}`
}

function validate(passwords: Passwords): FieldErrors<PasswordField> {
  const errors: FieldErrors<PasswordField> = {}
  if (passwords.currentPassword === '') {
    errors.currentPassword = 'Nhập mật khẩu đăng nhập'
  }
  if (passwords.filePassword.length < minFilePasswordLength) {
    errors.filePassword = `Mật khẩu file phải có ít nhất ${String(minFilePasswordLength)} ký tự`
  }
  if (passwords.confirmPassword !== passwords.filePassword) {
    errors.confirmPassword = 'Hai lần nhập mật khẩu file chưa giống nhau'
  } else if (passwords.confirmPassword === '') {
    errors.confirmPassword = 'Gõ lại mật khẩu file'
  }
  return errors
}
