import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { saveDownloadedFile } from '../../../shared/api/saveDownloadedFile'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { Sheet } from '../../../shared/sheet/Sheet'
import { printPathOf } from './exportPaths'
import { exportsApi, fundParts, fundsReport, type ExportTarget, type FundPart } from './exportsApi'
import './exports.css'

interface ExportSheetProps {
  /** Tên báo cáo, ví dụ "Báo cáo quỹ". */
  title: string
  target: ExportTarget
  /** Thời gian và bộ lọc màn trước đang dùng, để người dùng biết file có gì (M19). */
  filterLines: readonly string[]
  onClose: () => void
}

const allFundParts: readonly FundPart[] = fundParts.map((part) => part.value)

/**
 * M19: tải Excel hoặc mở bản in để in, lưu PDF (thiết kế 1.26). Lấy đúng bộ lọc của màn trước, không chọn lại;
 * báo cáo quỹ chọn thêm phần Tiền mặt, Tài khoản, Tổng hợp (mặc định cả ba).
 */
export function ExportSheet({ title, target, filterLines, onClose }: ExportSheetProps) {
  const isFundReport = target.report === fundsReport
  const [parts, setParts] = useState<readonly FundPart[]>(allFundParts)
  const isOnline = useOnlineStatus()
  const download = useMutation({
    mutationFn: (selected: ExportTarget) => exportsApi.excel(selected),
    onSuccess: saveDownloadedFile,
  })
  const selectedTarget = isFundReport
    ? { ...target, params: { ...target.params, parts: parts.join(',') } }
    : target
  const hasPart = !isFundReport || parts.length > 0

  return (
    <Sheet title="Xuất báo cáo" onClose={onClose}>
      <div className="form">
        <div>
          <p className="export-title">{title}</p>
          {filterLines.map((line) => (
            <p key={line} className="export-filter">
              {line}
            </p>
          ))}
        </div>
        {isFundReport && <FundPartsField parts={parts} onChange={setParts} hasError={!hasPart} />}
        {download.isPending && <p role="status">Đang tạo file...</p>}
        {download.error && (
          <div className="form-error" role="alert">
            <p>{errorMessageOf(download.error)}</p>
            <button
              type="button"
              className="button"
              onClick={() => {
                download.mutate(selectedTarget)
              }}
            >
              Thử lại
            </button>
          </div>
        )}
        <button
          type="button"
          className="button-primary full-width"
          disabled={!isOnline || !hasPart || download.isPending}
          onClick={() => {
            download.mutate(selectedTarget)
          }}
        >
          Tải Excel
        </button>
        {!isOnline && (
          <p className="note">Mất mạng: chưa tải được file. Có mạng lại thì bấm lại.</p>
        )}
        {hasPart ? (
          <Link className="button full-width" to={printPathOf(selectedTarget)}>
            In hoặc lưu PDF
          </Link>
        ) : (
          <button type="button" className="button full-width" disabled>
            In hoặc lưu PDF
          </button>
        )}
      </div>
    </Sheet>
  )
}

interface FundPartsFieldProps {
  parts: readonly FundPart[]
  onChange: (parts: readonly FundPart[]) => void
  hasError: boolean
}

function FundPartsField({ parts, onChange, hasError }: FundPartsFieldProps) {
  return (
    <fieldset
      className="export-parts"
      aria-invalid={hasError}
      aria-describedby={hasError ? 'export-parts-error' : undefined}
    >
      <legend className="field-label">Phần cần xuất</legend>
      {fundParts.map((part) => (
        <label key={part.value} className="switch">
          <input
            type="checkbox"
            checked={parts.includes(part.value)}
            onChange={(event) => {
              // Giữ thứ tự Tiền mặt, Tài khoản, Tổng hợp như file (mục 10.2)
              const next = event.target.checked
                ? allFundParts.filter((value) => value === part.value || parts.includes(value))
                : parts.filter((value) => value !== part.value)
              onChange(next)
            }}
          />
          {part.label}
        </label>
      ))}
      {hasError && (
        <p id="export-parts-error" className="field-error">
          Chọn ít nhất một phần
        </p>
      )}
    </fieldset>
  )
}
