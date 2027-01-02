import { DeleteCarWashItem } from '../trash/DeleteCarWashItem'
import { useMutation, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { labelWhileSending } from '../../../shared/form/labelWhileSending'
import { OfflineSaveNote } from '../../../shared/network/OfflineSaveNote'
import { useOnlineStatus } from '../../../shared/network/useOnlineStatus'
import { PageHeader } from '../../../shared/PageHeader'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { cashbookApi, expenseTypesQueryKey, type ExpenseTypeSummary } from './cashbookApi'
import { ExpenseTypeSheet } from './ExpenseTypeSheet'
import { useExpenseTypes } from './useCashbook'
import './cashbook.css'

/** M20, mục Loại chi: thêm, đổi tên, ngừng dùng, xoá (F52, F54). */
export function ExpenseTypesPage() {
  const typesQuery = useExpenseTypes()
  return (
    <div className="cashbook-settings list-page">
      <PageHeader title="Loại chi" back={{ to: '..', label: 'Cài đặt' }} />
      <ScreenStateView
        state={queryScreenState(typesQuery)}
        emptyMessage=""
        onRetry={() => {
          void typesQuery.refetch()
        }}
      >
        {(types) => <ExpenseTypeList types={types} />}
      </ScreenStateView>
    </div>
  )
}

function ExpenseTypeList({ types }: { types: readonly ExpenseTypeSummary[] }) {
  const [editing, setEditing] = useState<ExpenseTypeSummary | 'new' | null>(null)
  const queryClient = useQueryClient()
  // Ghi cần máy chủ (bảng 4.10)
  const isOnline = useOnlineStatus()
  const toggle = useMutation({
    mutationFn: (type: ExpenseTypeSummary) =>
      cashbookApi.expenseTypeAction(type.id, type.isActive ? 'deactivate' : 'activate'),
    onSettled: () => queryClient.invalidateQueries({ queryKey: expenseTypesQueryKey }),
  })

  return (
    <>
      <OfflineSaveNote isOnline={isOnline} />
      <p className="note">
        Ngừng dùng hoặc xoá thì phiếu cũ vẫn giữ tên. Đổi tên thì báo cáo cũ cũng đổi theo.
      </p>
      <ul className="card-rows">
        {types.map((type) => (
          <li key={type.id} className="settings-row">
            <div className="settings-row-text">
              <span className="settings-row-name">{type.name}</span>
              {!type.isActive && <span className="status-chip">Ngừng dùng</span>}
            </div>
            <div className="settings-row-actions">
              <button
                type="button"
                className="button"
                aria-label={`Sửa ${type.name}`}
                onClick={() => {
                  setEditing(type)
                }}
              >
                Sửa
              </button>
              <button
                type="button"
                className="button"
                aria-label={`${type.isActive ? 'Ngừng dùng' : 'Dùng lại'} ${type.name}`}
                disabled={!isOnline || toggle.isPending}
                onClick={() => {
                  toggle.mutate(type)
                }}
              >
                {labelWhileSending(
                  toggle.isPending && toggle.variables.id === type.id,
                  type.isActive ? 'Ngừng dùng' : 'Dùng lại',
                )}
              </button>
              <DeleteCarWashItem
                kind="EXPENSE_TYPE"
                entityId={type.id}
                label="Xoá"
                name={type.name}
                isInList
              />
            </div>
            {toggle.error && toggle.variables.id === type.id && (
              <p className="form-error" role="alert">
                {errorMessageOf(toggle.error)}
              </p>
            )}
          </li>
        ))}
      </ul>
      <button
        type="button"
        className="button-primary full-width list-page-action"
        onClick={() => {
          setEditing('new')
        }}
      >
        + Thêm loại chi
      </button>
      {editing !== null && (
        <ExpenseTypeSheet
          type={editing === 'new' ? null : editing}
          onClose={() => {
            setEditing(null)
          }}
        />
      )}
    </>
  )
}
