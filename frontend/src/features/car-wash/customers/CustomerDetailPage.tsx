import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { useParams } from 'react-router'
import { useSession } from '../../auth/session'
import { errorMessageOf } from '../../../shared/api/errorMessages'
import { BackLink } from '../../../shared/BackLink'
import { PageHeading } from '../../../shared/PageHeading'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { customersApi, type CustomerAction, type CustomerSummary } from './customersApi'
import { CustomerLabels } from './CustomerLabels'
import { CustomerSheet } from './CustomerSheet'
import { useCustomer, useRefreshCustomers } from './useCustomers'
import './customers.css'

/** Chi tiết khách (M21): thông tin, Sửa (cả hai vai trò); Cho phép nợ, Ngừng dùng (chủ tiệm). */
export function CustomerDetailPage() {
  const customerId = Number(useParams().customerId)
  const customerQuery = useCustomer(customerId)
  return (
    <div className="customers-page">
      <BackLink to=".." label="Khách hàng" />
      <ScreenStateView
        state={queryScreenState(customerQuery)}
        emptyMessage=""
        onRetry={() => {
          void customerQuery.refetch()
        }}
      >
        {(customer) => <CustomerDetail customer={customer} />}
      </ScreenStateView>
    </div>
  )
}

function CustomerDetail({ customer }: { customer: CustomerSummary }) {
  const { user } = useSession()
  const [isEditing, setIsEditing] = useState(false)
  const refresh = useRefreshCustomers()
  const action = useMutation({
    mutationFn: (customerAction: CustomerAction) => customersApi.act(customer.id, customerAction),
    onSettled: refresh,
  })

  return (
    <>
      <PageHeading title={customer.name} />
      <CustomerLabels customer={customer} />
      <dl className="customer-details">
        <div>
          <dt>Số điện thoại</dt>
          <dd>{customer.phone ?? 'Chưa có'}</dd>
        </div>
        <div>
          <dt>Biển số</dt>
          <dd>{customer.licensePlate ?? 'Chưa có'}</dd>
        </div>
      </dl>
      {action.error && (
        <p className="form-error" role="alert">
          {errorMessageOf(action.error)}
        </p>
      )}
      <div className="customer-actions">
        <button
          type="button"
          className="button"
          onClick={() => {
            setIsEditing(true)
          }}
        >
          Sửa
        </button>
        {user.role === 'OWNER' && (
          <>
            <button
              type="button"
              className="button"
              disabled={action.isPending}
              onClick={() => {
                action.mutate(customer.canOweDebt ? 'disallow-debt' : 'allow-debt')
              }}
            >
              {customer.canOweDebt ? 'Không cho nợ nữa' : 'Cho phép nợ'}
            </button>
            <button
              type="button"
              className="button"
              disabled={action.isPending}
              onClick={() => {
                action.mutate(customer.isActive ? 'deactivate' : 'activate')
              }}
            >
              {customer.isActive ? 'Ngừng dùng' : 'Dùng lại'}
            </button>
          </>
        )}
      </div>
      {isEditing && (
        <CustomerSheet
          customer={customer}
          onSaved={() => {
            setIsEditing(false)
          }}
          onClose={() => {
            setIsEditing(false)
          }}
        />
      )}
    </>
  )
}
