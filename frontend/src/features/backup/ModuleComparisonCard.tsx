import { formatDateTime } from '../../shared/format/dateTime'
import type { BackupModule, ModuleComparison, RecordGroupComparison } from './backupApi'
import { moduleLabels } from './backupReminder'

const groupLabels: Readonly<Record<BackupModule, Readonly<Record<string, string>>>> = {
  'car-wash': {
    orders: 'Đơn hàng',
    vouchers: 'Phiếu quỹ, thu nợ, kho',
    catalog: 'Hàng hoá, khách hàng',
    other: 'Dòng chi tiết, cài đặt',
  },
  rental: {
    leases: 'Hợp đồng',
    bills: 'Hoá đơn',
    vouchers: 'Phiếu quỹ',
    tenants: 'Phòng, khách thuê',
    other: 'Dòng chi tiết, cài đặt',
  },
}

const unusableReasons: Readonly<Record<string, string>> = {
  BACKUP_ACCOUNTS_MISMATCH:
    'Có tài khoản trên hệ thống trùng số với một người khác trong file, nạp sẽ ghi nhầm người làm.',
  BACKUP_BEFORE_TEST_DATA_RESET: 'Phần này đã xoá dữ liệu thử sau khi tạo file.',
}

interface ModuleComparisonCardProps {
  comparison: ModuleComparison
  isChosen: boolean
  onToggle: () => void
}

/** Kết quả so của một phần (M26): chỉ phần "File mới hơn" mới chọn nạp được. */
export function ModuleComparisonCard({
  comparison,
  isChosen,
  onToggle,
}: ModuleComparisonCardProps) {
  const label = moduleLabels[comparison.module]
  const canImport = comparison.outcome === 'FILE_NEWER'

  return (
    <section className="backup-choices" aria-label={`Kết quả phần ${label.toLowerCase()}`}>
      <label className="backup-choice">
        <input type="checkbox" checked={isChosen} disabled={!canImport} onChange={onToggle} />
        <strong className="backup-choice-label">{label}</strong>
        <OutcomeChip comparison={comparison} />
      </label>
      <div className="backup-result">
        <OutcomeDetails comparison={comparison} />
      </div>
    </section>
  )
}

function OutcomeChip({ comparison }: { comparison: ModuleComparison }) {
  switch (comparison.outcome) {
    case 'FILE_NEWER':
      return <span className="status-chip status-chip-success">File mới hơn</span>
    case 'UP_TO_DATE':
      return <span className="status-chip">Đã đủ</span>
    default:
      return <span className="status-chip status-chip-warning">Không nạp được</span>
  }
}

function OutcomeDetails({ comparison }: { comparison: ModuleComparison }) {
  switch (comparison.outcome) {
    case 'FILE_NEWER':
      return <NewerDetails comparison={comparison} />
    case 'UP_TO_DATE':
      return <p>Hệ thống đã có đủ dữ liệu của file này.</p>
    case 'DIVERGED':
      return <DivergedDetails comparison={comparison} />
    case 'UNUSABLE':
      return (
        <p>
          {unusableReasons[comparison.unusableReason ?? ''] ?? 'Không dùng được file này.'}
          {comparison.mismatchedUsernames.length > 0 &&
            ` Tài khoản: ${comparison.mismatchedUsernames.join(', ')}.`}
        </p>
      )
  }
}

function NewerDetails({ comparison }: { comparison: ModuleComparison }) {
  const changed = comparison.groups.filter((group) => group.added + group.updated > 0)
  return (
    <>
      <p className="note">
        {comparison.systemDataUntil === null
          ? 'Hệ thống chưa có dữ liệu phần này'
          : `Hệ thống đang có dữ liệu đến ${formatDateTime(comparison.systemDataUntil)}`}
      </p>
      <dl className="backup-facts">
        {changed.map((group) => (
          <Fact key={group.name} label={groupLabel(comparison, group)} value={changeText(group)} />
        ))}
        {comparison.addedAccounts.length > 0 && (
          <Fact label="Tài khoản thêm mới" value={comparison.addedAccounts.join(', ')} />
        )}
        {comparison.changedAccounts.length > 0 && (
          <Fact label="Tài khoản sẽ đổi" value={comparison.changedAccounts.join(', ')} />
        )}
      </dl>
    </>
  )
}

function DivergedDetails({ comparison }: { comparison: ModuleComparison }) {
  const { groups } = comparison
  return (
    <>
      <p>Hệ thống và file mỗi bên có phần riêng, nạp sẽ sai số liệu.</p>
      <dl className="backup-facts">
        <Fact
          label="Chỉ có ở hệ thống"
          value={countsText(comparison, (group) => group.onlyInSystem)}
        />
        <Fact label="Chỉ có ở file" value={countsText(comparison, (group) => group.onlyInFile)} />
      </dl>
      {/* Trường hợp 46: người vận hành đối chiếu theo mã */}
      <details className="backup-codes">
        <summary>Xem mã để đối chiếu</summary>
        <Codes title="Hệ thống" codes={groups.flatMap((group) => group.systemCodes)} />
        <Codes title="File" codes={groups.flatMap((group) => group.fileCodes)} />
      </details>
    </>
  )
}

function Codes({ title, codes }: { title: string; codes: readonly string[] }) {
  return (
    <p>
      <strong>{title}:</strong> {codes.length === 0 ? 'không có mã' : codes.join(', ')}
    </p>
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

function groupLabel(comparison: ModuleComparison, group: RecordGroupComparison): string {
  return groupLabels[comparison.module][group.name] ?? group.name
}

function changeText({ added, updated }: RecordGroupComparison): string {
  const parts = [added > 0 && `thêm ${String(added)}`, updated > 0 && `cập nhật ${String(updated)}`]
  return parts.filter((part) => part !== false).join(', ')
}

function countsText(
  comparison: ModuleComparison,
  countOf: (group: RecordGroupComparison) => number,
): string {
  return comparison.groups
    .filter((group) => countOf(group) > 0)
    .map((group) => `${groupLabel(comparison, group)}: ${String(countOf(group))}`)
    .join('; ')
}
