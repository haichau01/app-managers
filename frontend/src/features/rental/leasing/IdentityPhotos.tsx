import { useMutation } from '@tanstack/react-query'
import { useState } from 'react'
import { usePropertyScope } from '../properties/usePropertyScope'
import { rentalApi, type DocumentSide, type TenantDetail } from '../rentalApi'
import { CameraIcon, LockIcon } from '../rentalIcons'
import { shrinkPhoto } from './shrinkPhoto'

/** Ảnh vừa chọn, đã thu nhỏ, chưa gửi. */
export type ChosenPhotos = Readonly<Partial<Record<DocumentSide, Blob>>>

// Máy chủ chỉ nhận ba kiểu này (mục 17.8); iPhone thấy danh sách này thì tự đổi HEIC sang JPEG
const acceptedImageTypes = 'image/jpeg,image/png,image/webp'

const sideLabels: Readonly<Record<DocumentSide, string>> = { FRONT: 'trước', BACK: 'sau' }
const sides: readonly DocumentSide[] = ['FRONT', 'BACK']

interface IdentityPhotosProps {
  /** Bỏ trống khi thêm khách mới. */
  tenant: TenantDetail | undefined
  photos: ChosenPhotos
  onChoose: (side: DocumentSide, photo: Blob) => void
}

/** Ảnh CCCD hai mặt (PM06): xem ảnh đã lưu, chụp hoặc chọn ảnh mới. */
export function IdentityPhotos({ tenant, photos, onChoose }: IdentityPhotosProps) {
  const { property, canWrite } = usePropertyScope()
  const shrink = useMutation({
    // Rời màn là bỏ ảnh CCCD khỏi bộ nhớ (mục 17.8)
    gcTime: 0,
    mutationFn: ({ file }: { side: DocumentSide; file: File }) => shrinkPhoto(file),
    onSuccess: (photo, { side }) => {
      onChoose(side, photo)
    },
  })

  return (
    <div className="field">
      <h2 className="identity-photos-title">Ảnh CCCD hai mặt</h2>
      <div className="identity-photos">
        {sides.map((side) => (
          <PhotoTile
            key={side}
            label={`Ảnh mặt ${sideLabels[side]}`}
            isChosen={photos[side] !== undefined}
            savedUrl={savedUrlOf(property.id, tenant, side)}
          />
        ))}
      </div>
      {canWrite && (
        <div className="identity-photos">
          {sides.map((side) => (
            <PhotoButton
              key={side}
              side={side}
              hasPhoto={
                photos[side] !== undefined || savedUrlOf(property.id, tenant, side) !== null
              }
              isDisabled={shrink.isPending}
              onPick={(file) => {
                shrink.mutate({ side, file })
              }}
            />
          ))}
        </div>
      )}
      <p className="field-error" role="alert">
        {shrink.isError && 'Không đọc được ảnh này. Chọn ảnh JPEG, PNG hoặc WebP khác.'}
      </p>
    </div>
  )
}

function savedUrlOf(
  propertyId: number,
  tenant: TenantDetail | undefined,
  side: DocumentSide,
): string | null {
  const savedAt = side === 'FRONT' ? tenant?.frontPhotoUpdatedAt : tenant?.backPhotoUpdatedAt
  return tenant && savedAt ? rentalApi.tenantPhotoUrl(propertyId, tenant.id, side, savedAt) : null
}

interface PhotoButtonProps {
  side: DocumentSide
  hasPhoto: boolean
  isDisabled: boolean
  onPick: (file: File) => void
}

function PhotoButton({ side, hasPhoto, isDisabled, onPick }: PhotoButtonProps) {
  return (
    <label className="button button-plain identity-photo-button">
      <input
        className="visually-hidden"
        type="file"
        accept={acceptedImageTypes}
        aria-label={`${hasPhoto ? 'Đổi ảnh' : 'Chọn ảnh'} mặt ${sideLabels[side]}`}
        disabled={isDisabled}
        onChange={(event) => {
          const file = event.target.files?.[0]
          if (file !== undefined) {
            onPick(file)
          }
          // Chọn lại đúng file cũ vẫn phải nhận được
          event.target.value = ''
        }}
      />
      <CameraIcon />
      <span className="narrow-only">
        {/* Biểu tượng máy ảnh đã nói là chụp; ghi ngắn để vừa nửa hàng */}
        {hasPhoto ? 'Chụp lại' : `Mặt ${sideLabels[side]}`}
      </span>
      <span className="wide-only">
        Chọn {hasPhoto && 'lại '}mặt {sideLabels[side]}
      </span>
    </label>
  )
}

interface PhotoTileProps {
  label: string
  /** Vừa chọn ảnh mới, chưa lưu. CSP chỉ cho ảnh từ máy chủ nên chưa xem trước được. */
  isChosen: boolean
  savedUrl: string | null
}

function PhotoTile({ label, isChosen, savedUrl }: PhotoTileProps) {
  // Nhớ đúng đường dẫn đã lỗi: lưu ảnh mới thì đường dẫn đổi và ảnh được tải lại
  const [brokenUrl, setBrokenUrl] = useState<string | null>(null)

  if (!isChosen && savedUrl !== null && savedUrl !== brokenUrl) {
    return (
      <img
        className="identity-photo"
        src={savedUrl}
        alt={label}
        onError={() => {
          setBrokenUrl(savedUrl)
        }}
      />
    )
  }
  return (
    <div className="identity-photo identity-photo-empty">
      <LockIcon />
      <span>{label}</span>
      <span>{tileNoteOf(isChosen, savedUrl !== null)}</span>
    </div>
  )
}

function tileNoteOf(isChosen: boolean, isBroken: boolean): string {
  if (isChosen) {
    return 'Đã chọn, bấm Lưu để gửi'
  }
  return isBroken ? 'Không tải được ảnh' : 'Chưa có ảnh'
}
