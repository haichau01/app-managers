import { Link } from 'react-router'
import { formatDateTime } from '../../../shared/format/dateTime'
import { queryScreenState } from '../../../shared/screen-state/queryScreenState'
import { ScreenStateView } from '../../../shared/screen-state/ScreenStateView'
import { useIsDesktop } from '../../../shared/useIsDesktop'
import { useNoticeFromPreviousPage } from '../../../shared/useNoticeFromPreviousPage'
import type { PropertySummary } from '../rentalApi'
import { rentalPaths } from '../rentalPaths'
import { SectionHeading } from '../RentalSections'
import { StatusTag } from '../StatusTag'
import { useProperties } from '../useRental'
import { MaintenanceControl } from './MaintenanceControl'

/** PM14, mục Khu trọ: mọi khu, mở cài đặt, bật tắt bảo trì (PF01, PF21). */
export function PropertiesPage() {
  const query = useProperties()
  const isDesktop = useIsDesktop()
  const [notice] = useNoticeFromPreviousPage()
  const addLink = (
    <Link className="button-primary sticky-action" to={rentalPaths.newProperty}>
      + Thêm nhà trọ
    </Link>
  )

  return (
    <>
      <SectionHeading
        title="Nhà trọ"
        note={query.data && totalsOf(query.data)}
        action={isDesktop && addLink}
      />
      <p className="form-success" role="status">
        {notice}
      </p>
      <ScreenStateView
        state={queryScreenState(query, (properties) => properties.length === 0)}
        emptyMessage="Chưa có nhà trọ nào"
        onRetry={() => {
          void query.refetch()
        }}
      >
        {(properties) =>
          isDesktop ? (
            <PropertyTable properties={properties} />
          ) : (
            <ul className="rental-cards">
              {properties.map((property) => (
                <li key={property.id}>
                  <PropertyCard property={property} />
                </li>
              ))}
            </ul>
          )
        }
      </ScreenStateView>
      {!isDesktop && addLink}
    </>
  )
}

function totalsOf(properties: readonly PropertySummary[]): string {
  const roomCount = properties.reduce((total, property) => total + property.roomCount, 0)
  const occupiedCount = properties.reduce(
    (total, property) => total + property.occupiedRoomCount,
    0,
  )
  return `${String(properties.length)} nhà trọ · ${String(roomCount)} phòng · ${String(occupiedCount)} phòng đang thuê`
}

function managersOf(property: PropertySummary): string {
  return property.managerNames.length === 0 ? 'Chưa có quản lý' : property.managerNames.join(', ')
}

function PropertyCard({ property }: { property: PropertySummary }) {
  return (
    <article className="rental-card" aria-label={property.name}>
      <div className="rental-card-header">
        <div>
          <strong>{property.name}</strong> <span className="rental-muted">· {property.code}</span>
          <p className="note">
            {managersOf(property)} · {property.occupiedRoomCount}/{property.roomCount} phòng đang
            thuê
          </p>
        </div>
        {property.underMaintenanceSince === null ? (
          <StatusTag tone="ok">Hoạt động</StatusTag>
        ) : (
          <StatusTag tone="warn">Bảo trì</StatusTag>
        )}
      </div>
      <div className="rental-card-actions">
        <Link
          className="button"
          to={rentalPaths.propertySettings(property.id)}
          aria-label={`Cài đặt nhà trọ ${property.name}`}
        >
          Cài đặt nhà trọ
        </Link>
        <MaintenanceControl property={property} />
      </div>
    </article>
  )
}

function PropertyTable({ properties }: { properties: readonly PropertySummary[] }) {
  return (
    <>
      {properties.map(
        (property) =>
          property.underMaintenanceSince !== null && (
            <div key={property.id} className="rental-warning rental-warning-row" role="status">
              <span>
                <strong>{property.name} đang bảo trì</strong> từ{' '}
                {formatDateTime(property.underMaintenanceSince)}. Quản lý nhà trọ chỉ xem được, chưa
                ghi được.
              </span>
              <MaintenanceControl property={property} />
            </div>
          ),
      )}
      <div className="rental-table-frame">
        <table className="rental-table">
          <thead>
            <tr>
              <th scope="col">Mã</th>
              <th scope="col">Nhà trọ</th>
              <th scope="col" className="rental-number-cell">
                Đang thuê
              </th>
              <th scope="col">Quản lý</th>
              <th scope="col">Trạng thái</th>
              <th scope="col" className="rental-number-cell">
                Bảo trì
              </th>
            </tr>
          </thead>
          <tbody>
            {properties.map((property) => (
              <tr key={property.id}>
                <th scope="row">{property.code}</th>
                <td>
                  <Link
                    className="rental-table-link"
                    to={rentalPaths.propertySettings(property.id)}
                  >
                    {property.name}
                  </Link>
                  {property.address !== null && <p className="note">{property.address}</p>}
                </td>
                <td className="rental-number-cell">
                  {property.occupiedRoomCount} / {property.roomCount}
                </td>
                <td>{managersOf(property)}</td>
                <td>
                  {property.underMaintenanceSince === null ? (
                    <StatusTag tone="ok">Đang hoạt động</StatusTag>
                  ) : (
                    <StatusTag tone="warn">Đang bảo trì</StatusTag>
                  )}
                </td>
                <td className="rental-number-cell">
                  <MaintenanceControl property={property} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      <div className="rental-tips">
        <p className="rental-panel">
          <span className="note">Bấm tên nhà trọ</span>
          <br />
          Mở <strong>Cài đặt nhà trọ</strong>: tên, địa chỉ, giá điện nước, phí dịch vụ, quỹ.
        </p>
        <p className="rental-panel">
          <span className="note">Mã ngắn</span>
          <br />
          2–4 chữ cái, đứng đầu mã phiếu: <strong>KA-PT00012</strong>. Không đổi được sau khi tạo.
        </p>
      </div>
    </>
  )
}
