using AppManagers.Shared.Common;

namespace Rental.Domain.Leasing;

/// <summary>Lỗi của khách thuê, hợp đồng, tiền cọc (docs/design/glossary.md, "Mã lỗi nghiệp vụ").</summary>
public static class LeasingErrors
{
    public const string TenantNotFoundCode = "TENANT_NOT_FOUND";
    public const string InvalidPhoneCode = "INVALID_PHONE";
    public const string InvalidBirthDateCode = "INVALID_BIRTH_DATE";
    public const string InvalidIdNumberCode = "INVALID_ID_NUMBER";
    public const string InvalidDocumentImageCode = "INVALID_DOCUMENT_IMAGE";
    public const string DocumentImageTooLargeCode = "DOCUMENT_IMAGE_TOO_LARGE";
    public const string DocumentNotFoundCode = "DOCUMENT_NOT_FOUND";
    public const string TenantInRoomCode = "TENANT_IN_ROOM";
    public const string LeaseNotFoundCode = "LEASE_NOT_FOUND";
    public const string RoomNotVacantCode = "ROOM_NOT_VACANT";
    public const string InvalidLeaseDatesCode = "INVALID_LEASE_DATES";
    public const string InvalidDepositCode = "INVALID_DEPOSIT";
    public const string InvalidOccupantCountCode = "INVALID_OCCUPANT_COUNT";
    public const string InvalidVehicleCountCode = "INVALID_VEHICLE_COUNT";
    public const string InvalidMeterReadingCode = "INVALID_METER_READING";
    public const string DepositExceededCode = "DEPOSIT_EXCEEDED";
    public const string InvalidMoveOutDateCode = "INVALID_MOVE_OUT_DATE";
    public const string LeaseAlreadyEndedCode = "LEASE_ALREADY_ENDED";
    public const string MoveOutAmountChangedCode = "MOVE_OUT_AMOUNT_CHANGED";
    public const string MoveOutAlreadyCancelledCode = "MOVE_OUT_ALREADY_CANCELLED";
    public const string DepositRefundActiveCode = "DEPOSIT_REFUND_ACTIVE";
    public const string RoomHasNewerLeaseCode = "ROOM_HAS_NEWER_LEASE";
    public const string LeaseHasBillsCode = "LEASE_HAS_BILLS";

    /// <summary>Khách không có, hoặc là khách của khu khác: cùng một câu (mục 17.2).</summary>
    public static BusinessRuleException TenantNotFound() =>
        new(BusinessRuleKind.NotFound, TenantNotFoundCode, "Không tìm thấy khách thuê này.");

    public static BusinessRuleException InvalidPhone() =>
        new(BusinessRuleKind.Invalid, InvalidPhoneCode, "Số điện thoại phải có 9 đến 11 chữ số.");

    public static BusinessRuleException InvalidBirthDate() =>
        new(BusinessRuleKind.Invalid, InvalidBirthDateCode, "Ngày sinh không được ở tương lai hoặc trước năm 1900.");

    public static BusinessRuleException InvalidIdNumber() =>
        new(BusinessRuleKind.Invalid, InvalidIdNumberCode, "Số CCCD phải có 12 chữ số, hoặc 9 chữ số với CMND cũ.");

    public static BusinessRuleException InvalidDocumentImage() =>
        new(BusinessRuleKind.Invalid, InvalidDocumentImageCode, "Ảnh phải là JPEG, PNG hoặc WebP.");

    public static BusinessRuleException DocumentImageTooLarge() =>
        new(BusinessRuleKind.Invalid, DocumentImageTooLargeCode, "Ảnh không được quá 2 MB.");

    public static BusinessRuleException DocumentNotFound() =>
        new(BusinessRuleKind.NotFound, DocumentNotFoundCode, "Chưa có ảnh CCCD này.");

    /// <summary>Chỉ xoá ảnh CCCD của khách đã trả phòng (mục 17.2, 17.8).</summary>
    public static BusinessRuleException TenantInRoom() =>
        new(BusinessRuleKind.Conflict, TenantInRoomCode, "Khách đang ở phòng trọ, chưa xoá ảnh CCCD được.");

    public static BusinessRuleException LeaseNotFound() =>
        new(BusinessRuleKind.NotFound, LeaseNotFoundCode, "Không tìm thấy hợp đồng đang hiệu lực này.");

    public static BusinessRuleException RoomNotVacant() =>
        new(BusinessRuleKind.Conflict, RoomNotVacantCode, "Phòng không còn trống. Tải lại danh sách phòng để xem.");

    public static BusinessRuleException InvalidLeaseDates() =>
        new(BusinessRuleKind.Invalid, InvalidLeaseDatesCode, "Nhập ngày vào; ngày hết hạn không được trước ngày vào.");

    public static BusinessRuleException InvalidOccupantCount() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidOccupantCountCode,
            $"Số người phải từ 1 đến {LeaseTerms.MaxCount} và không ít hơn số khách đã ghi tên ở phòng.");

    public static BusinessRuleException InvalidVehicleCount() =>
        new(BusinessRuleKind.Invalid, InvalidVehicleCountCode, $"Số xe phải từ 0 đến {LeaseTerms.MaxCount}.");

    public static BusinessRuleException InvalidMeterReading() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidMeterReadingCode,
            "Chỉ số điện, nước phải từ 0 đến 9.999.999,9 và tối đa 1 chữ số lẻ.");

    /// <summary>Nhận quá số cọc ghi ở hợp đồng, hoặc sửa số cọc thấp hơn số đang giữ.</summary>
    public static BusinessRuleException DepositExceeded() =>
        new(BusinessRuleKind.Conflict, DepositExceededCode, "Tiền cọc đang giữ không được quá tiền cọc ghi ở hợp đồng.");

    public static BusinessRuleException InvalidMoveOutDate() =>
        new(BusinessRuleKind.Invalid, InvalidMoveOutDateCode, "Ngày trả phòng không được trước ngày vào hoặc ở tương lai.");

    public static BusinessRuleException LeaseAlreadyEnded() =>
        new(BusinessRuleKind.Conflict, LeaseAlreadyEndedCode, "Hợp đồng này đã trả phòng. Tải lại để xem.");

    /// <summary>Máy khác vừa thu tiền, nhận cọc hoặc đổi giá: người dùng phải thấy số mới trước khi đưa tiền cho khách.</summary>
    public static BusinessRuleException MoveOutAmountChanged() =>
        new(BusinessRuleKind.Conflict, MoveOutAmountChangedCode, "Số tiền quyết toán vừa thay đổi. Xem lại số mới rồi bấm lại.");

    public static BusinessRuleException MoveOutAlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, MoveOutAlreadyCancelledCode, "Lần trả phòng này đã được huỷ, hợp đồng đang hiệu lực. Tải lại để xem.");

    /// <summary>17.5 quy tắc 21.</summary>
    public static BusinessRuleException DepositRefundActive() =>
        new(BusinessRuleKind.Conflict, DepositRefundActiveCode, "Huỷ phiếu chi Trả cọc của phòng này ở Sổ quỹ trước, rồi mới huỷ trả phòng.");

    /// <summary>17.5 quy tắc 21.</summary>
    public static BusinessRuleException RoomHasNewerLease() =>
        new(BusinessRuleKind.Conflict, RoomHasNewerLeaseCode, "Phòng đã có hợp đồng mới, không huỷ lần trả phòng này được.");

    /// <summary>17.5 quy tắc 23a.</summary>
    public static BusinessRuleException LeaseHasBills() =>
        new(BusinessRuleKind.Conflict, LeaseHasBillsCode, "Hợp đồng đã có hoá đơn. Huỷ các hoá đơn đó trước, rồi mới xoá hợp đồng.");
}
