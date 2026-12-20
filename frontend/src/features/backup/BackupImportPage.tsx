import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState, type SubmitEvent } from 'react'
import { ApiError } from '../../shared/api/ApiError'
import { errorMessageOf } from '../../shared/api/errorMessages'
import { RequiredField } from '../../shared/form/RequiredField'
import { useFieldErrors, type FieldErrors } from '../../shared/form/useFieldErrors'
import { formatDateTime } from '../../shared/format/dateTime'
import { useOnlineStatus } from '../../shared/network/useOnlineStatus'
import { PageHeader } from '../../shared/PageHeader'
import { PasswordInput } from '../auth/PasswordInput'
import { useSession } from '../auth/session'
import { backupApi, type BackupComparison, type BackupModule } from './backupApi'
import { moduleLabels } from './backupReminder'
import { ConfirmImportSheet } from './ConfirmImportSheet'
import { importBackupUntilKnown, NotImportedError } from './importBackupUntilKnown'
import { ModuleComparisonCard } from './ModuleComparisonCard'
import './backup.css'

type ImportField = 'file' | 'filePassword' | 'currentPassword'

interface ImportForm {
  readonly file: File | null
  readonly filePassword: string
  readonly currentPassword: string
}

const fieldOrder: readonly ImportField[] = ['file', 'filePassword', 'currentPassword']
const emptyForm: ImportForm = { file: null, filePassword: '', currentPassword: '' }

// Mã lỗi máy chủ thuộc về một ô thì báo ngay dưới ô đó (docs/design/glossary.md)
const fieldErrorByCode: Readonly<Record<string, { field: ImportField; message: string }>> = {
  CURRENT_PASSWORD_WRONG: { field: 'currentPassword', message: 'Mật khẩu đăng nhập không đúng' },
  BACKUP_FILE_UNREADABLE: {
    field: 'filePassword',
    message: 'Sai mật khẩu file, hoặc file hỏng, thiếu đuôi',
  },
}

interface CheckedFile {
  readonly file: File
  readonly filePassword: string
  readonly currentPassword: string
  readonly comparison: BackupComparison
}

/** M26, trang Nạp từ file (F51, mục 4.11): kiểm tra file, xem kết quả so, rồi mới nạp. */
export function BackupImportPage() {
  const [checked, setChecked] = useState<CheckedFile | null>(null)
  const [notice, setNotice] = useState('')

  return (
    <div className="backup-page">
      <PageHeader title="Nạp từ file" back={{ to: '..', label: 'Sao lưu dữ liệu' }} />
      {/* Luôn có trong trang để trình đọc màn hình đọc câu mới */}
      <p className="form-success" role="status">
        {notice}
      </p>
      {checked === null ? (
        <CheckFileForm
          onChecked={(result) => {
            setNotice('')
            setChecked(result)
          }}
        />
      ) : (
        <ComparisonResult
          checked={checked}
          onBack={() => {
            setChecked(null)
          }}
          onImported={(message) => {
            setNotice(message)
            setChecked(null)
          }}
        />
      )}
    </div>
  )
}

function CheckFileForm({ onChecked }: { onChecked: (checked: CheckedFile) => void }) {
  const isOnline = useOnlineStatus()
  const [form, setForm] = useState(emptyForm)
  const { fieldErrors, showFieldErrors, inputRef } = useFieldErrors(fieldOrder)
  const [formError, setFormError] = useState('')

  const compare = useMutation({
    mutationFn: async ({ file, ...passwords }: ImportForm & { file: File }) => ({
      file,
      ...passwords,
      comparison: await backupApi.compare(passwords, file),
    }),
    onSuccess: onChecked,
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
    const errors = validate(form)
    showFieldErrors(errors)
    if (form.file === null || Object.keys(errors).length > 0) {
      return
    }
    compare.mutate({ ...form, file: form.file }, { onError: showError })
  }

  function renderPassword(field: 'filePassword' | 'currentPassword', label: string) {
    const id = `backup-import-${field}`
    return (
      <RequiredField id={id} label={label} error={fieldErrors[field]}>
        {(describedBy) => (
          <PasswordInput
            ref={inputRef(field)}
            id={id}
            value={form[field]}
            onChange={(value) => {
              setForm((current) => ({ ...current, [field]: value }))
            }}
            // Mật khẩu file không phải mật khẩu đăng nhập: không để trình duyệt tự điền nhầm
            autoComplete={field === 'currentPassword' ? 'current-password' : 'new-password'}
            describedBy={describedBy}
            isInvalid={fieldErrors[field] !== undefined}
          />
        )}
      </RequiredField>
    )
  }

  return (
    <form className="form" noValidate onSubmit={handleSubmit}>
      <p className="backup-reminder">
        Làm <strong>ngoài giờ bán</strong>, ngay sau khi khôi phục và{' '}
        <strong>trước khi ghi đơn, phiếu mới</strong>. Kiểm tra file chưa làm thay đổi dữ liệu.
      </p>
      <fieldset className="backup-fieldset" disabled={compare.isPending}>
        <legend className="visually-hidden">File cần nạp</legend>
        <div className="backup-passwords">
          <RequiredField id="backup-import-file" label="File sao lưu" error={fieldErrors.file}>
            {(describedBy) => (
              <input
                ref={inputRef('file')}
                id="backup-import-file"
                className="text-input backup-file-input"
                type="file"
                aria-required="true"
                aria-invalid={fieldErrors.file !== undefined}
                aria-describedby={describedBy}
                onChange={(event) => {
                  const file = event.target.files?.[0] ?? null
                  setForm((current) => ({ ...current, file }))
                }}
              />
            )}
          </RequiredField>
          {renderPassword('filePassword', 'Mật khẩu file')}
          {renderPassword('currentPassword', 'Mật khẩu đăng nhập')}
        </div>
      </fieldset>
      <p className="form-error" role="alert">
        {formError}
      </p>
      <p className="note" role="status">
        {compare.isPending &&
          'Đang gửi và kiểm tra file, có thể mất vài phút. Đừng đóng trang này.'}
      </p>
      {!isOnline && <p className="note">Mất mạng: chưa kiểm tra được file.</p>}
      <button
        type="submit"
        className="button-primary full-width"
        disabled={compare.isPending || !isOnline}
      >
        {compare.isPending ? 'Đang kiểm tra…' : 'Kiểm tra file'}
      </button>
    </form>
  )
}

function ComparisonResult({
  checked,
  onBack,
  onImported,
}: {
  checked: CheckedFile
  onBack: () => void
  onImported: (notice: string) => void
}) {
  const { file, filePassword, currentPassword, comparison } = checked
  const { endSession } = useSession()
  const queryClient = useQueryClient()
  const importable = comparison.modules
    .filter(({ outcome }) => outcome === 'FILE_NEWER')
    .map(({ module }) => module)
  const [chosen, setChosen] = useState<readonly BackupModule[]>(importable)
  const [isConfirming, setIsConfirming] = useState(false)
  const [isCheckingResult, setIsCheckingResult] = useState(false)

  const importing = useMutation({
    mutationFn: () =>
      importBackupUntilKnown(
        { modules: chosen, shopName: comparison.shopName, filePassword, currentPassword },
        file,
        () => {
          setIsCheckingResult(true)
        },
      ),
    onSuccess: async () => {
      const done = `Đã nạp xong ${chosenLabel}. Dữ liệu đã đến ${formatDateTime(comparison.fileCreatedAt)}.`
      if (endsEverySession) {
        endSession(
          `${done} Mời đăng nhập lại. Đơn bán khi mất mạng còn trên điện thoại sẽ tự gửi lên sau khi đăng nhập.`,
        )
        return
      }
      onImported(done)
      await queryClient.invalidateQueries()
    },
    onSettled: () => {
      setIsCheckingResult(false)
    },
  })

  const chosenLabel =
    chosen.length === 2 ? 'cả hai phần' : chosen.map((module) => lowerLabel(module)).join('')
  // Danh sách thiết bị nằm ở phần rửa xe (mục 4.11, quy tắc 5)
  const endsEverySession = chosen.includes('car-wash')

  return (
    <div className="form">
      <dl className="backup-facts backup-passwords">
        <Fact label="File" value={file.name} />
        <Fact label="Tạo lúc" value={formatDateTime(comparison.fileCreatedAt)} />
        <Fact label="Tiệm trong file" value={comparison.shopName} />
      </dl>
      <h2 className="section-label">
        {importable.length > 0 ? 'Chọn phần muốn nạp' : 'Kết quả kiểm tra'}
      </h2>
      {comparison.modules.map((module) => (
        <ModuleComparisonCard
          key={module.module}
          comparison={module}
          isChosen={chosen.includes(module.module)}
          onToggle={() => {
            setChosen((current) =>
              current.includes(module.module)
                ? current.filter((name) => name !== module.module)
                : [...current, module.module],
            )
          }}
        />
      ))}
      {chosen.length > 0 && (
        <>
          <p className="backup-reminder">{effectNote(chosen)}</p>
          <button
            type="button"
            className="button-primary full-width"
            onClick={() => {
              importing.reset()
              setIsConfirming(true)
            }}
          >
            Nạp dữ liệu {chosenLabel}
          </button>
        </>
      )}
      <button type="button" className="button full-width" onClick={onBack}>
        Chọn file khác
      </button>
      {isConfirming && (
        <ConfirmImportSheet
          chosenLabel={chosenLabel}
          shopName={comparison.shopName}
          fileCreatedAt={comparison.fileCreatedAt}
          isPending={importing.isPending}
          isCheckingResult={isCheckingResult}
          error={importing.error && importErrorMessage(importing.error)}
          onConfirm={() => {
            importing.mutate()
          }}
          onClose={() => {
            setIsConfirming(false)
          }}
        />
      )}
    </div>
  )
}

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <div className="backup-fact">
      <dt>{label}</dt>
      <dd>{value}</dd>
    </div>
  )
}

function lowerLabel(module: BackupModule): string {
  return moduleLabels[module].toLowerCase()
}

// Mục 4.11 bước 5
function effectNote(chosen: readonly BackupModule[]): string {
  if (chosen.length === 2) {
    return 'Nạp xong, mọi người phải đăng nhập lại.'
  }
  return chosen[0] === 'car-wash'
    ? 'Nạp xong, mọi người phải đăng nhập lại. Dữ liệu nhà trọ không đổi.'
    : 'Dữ liệu rửa xe không đổi, việc bán hàng không gián đoạn.'
}

function importErrorMessage(error: Error): string {
  return error instanceof NotImportedError
    ? 'Chưa nạp được. Dữ liệu giữ nguyên như trước. Kiểm tra mạng rồi thử lại.'
    : errorMessageOf(error)
}

function validate(form: ImportForm): FieldErrors<ImportField> {
  const errors: FieldErrors<ImportField> = {}
  if (form.file === null) {
    errors.file = 'Chọn file sao lưu'
  }
  if (form.filePassword === '') {
    errors.filePassword = 'Nhập mật khẩu file'
  }
  if (form.currentPassword === '') {
    errors.currentPassword = 'Nhập mật khẩu đăng nhập'
  }
  return errors
}
