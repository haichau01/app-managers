import { useState } from 'react'
import { formatDate } from '../../../shared/format/dateTime'
import { formatMoney } from '../../../shared/format/money'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { usePropertyScope } from '../properties/usePropertyScope'
import type { Fund } from '../rentalApi'
import { bankAccountNote } from '../rentalLabels'
import { SectionHeading } from '../RentalSections'
import { StatusTag } from '../StatusTag'
import { useFunds } from '../useRental'
import { FundSheet } from './FundSheet'

/** PM16, mục Quỹ và tài khoản (PF22): một quỹ tiền mặt và các tài khoản ngân hàng riêng của khu (R-Q2). */
export function FundsPage() {
  const { property, canWrite } = usePropertyScope()
  // 'new' là đang thêm tài khoản; null là không mở bảng
  const [openFund, setOpenFund] = useState<Fund | 'new' | null>(null)
  const query = useFunds(property.id)

  return (
    <>
      <SectionHeading
        title="Quỹ và tài khoản"
        note="Một quỹ tiền mặt và các tài khoản ngân hàng riêng."
      />
      <ScreenStateView
        state={queryScreenState(query)}
        emptyMessage=""
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(funds) => (
          <ul className="rental-rows">
            {funds
              .filter((fund) => !fund.isDeleted)
              .map((fund) => (
                <li key={fund.id}>
                  <button
                    type="button"
                    className="rental-row"
                    onClick={() => {
                      setOpenFund(fund)
                    }}
                  >
                    <span className="rental-row-text">
                      <span>
                        <strong>{fund.name}</strong>{' '}
                        {!fund.isActive && <StatusTag tone="idle">Ngừng dùng</StatusTag>}
                      </span>
                      {bankAccountNote(fund) !== '' && (
                        <span className="note">{bankAccountNote(fund)}</span>
                      )}
                      <span className="note">
                        Số dư ban đầu {formatMoney(fund.openingBalance)}, từ{' '}
                        {formatDate(fund.startDate)}
                      </span>
                    </span>
                    <span className="rental-chevron" aria-hidden="true">
                      ›
                    </span>
                  </button>
                </li>
              ))}
          </ul>
        )}
      </ScreenStateView>
      {canWrite && (
        <button
          type="button"
          className="button-primary sticky-action rental-section-action"
          onClick={() => {
            setOpenFund('new')
          }}
        >
          + Thêm tài khoản
        </button>
      )}
      {openFund !== null && (
        <FundSheet
          fund={openFund === 'new' ? undefined : openFund}
          onClose={() => {
            setOpenFund(null)
          }}
        />
      )}
    </>
  )
}
