import { useMatch, useOutletContext } from 'react-router'
import type { PropertyChoice } from '../rentalApi'
import { propertyPathPattern } from '../rentalPaths'

export interface PropertyScopeValue {
  readonly property: PropertyChoice
  /** Khu đang bảo trì thì chỉ cấp cao nhất ghi được (mục 17.2). */
  readonly canWrite: boolean
}

/** Khu đang mở, do PropertyScope cung cấp cho mọi trang của khu. */
export function usePropertyScope(): PropertyScopeValue {
  return useOutletContext<PropertyScopeValue>()
}

/** Id khu trên đường dẫn đang mở; undefined khi đang ở trang không thuộc khu nào. */
export function useOpenPropertyId(): number | undefined {
  const propertyId = useMatch(propertyPathPattern)?.params.propertyId
  return propertyId === undefined ? undefined : Number(propertyId)
}
