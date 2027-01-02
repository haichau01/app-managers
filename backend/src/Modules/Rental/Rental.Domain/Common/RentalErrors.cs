using AppManagers.Shared.Common;

namespace Rental.Domain.Common;

/// <summary>Lỗi nghiệp vụ của phòng trọ (docs/design/glossary.md, "Mã lỗi nghiệp vụ").</summary>
public static class RentalErrors
{
    public const string PropertyNotFoundCode = "PROPERTY_NOT_FOUND";
    public const string PropertyUnderMaintenanceCode = "PROPERTY_UNDER_MAINTENANCE";
    public const string PropertyCodeTakenCode = "PROPERTY_CODE_TAKEN";
    public const string RoomNotFoundCode = "ROOM_NOT_FOUND";
    public const string RoomCodeTakenCode = "ROOM_CODE_TAKEN";
    public const string RoomOccupiedCode = "ROOM_OCCUPIED";
    public const string RoomHasLeasesCode = "ROOM_HAS_LEASES";
    public const string RoomNotSettledCode = "ROOM_NOT_SETTLED";
    public const string PropertyHasDataCode = "PROPERTY_HAS_DATA";
    public const string PropertyNotSettledCode = "PROPERTY_NOT_SETTLED";
    public const string PropertyCodeMismatchCode = "PROPERTY_CODE_MISMATCH";
    public const string ServiceFeeNotFoundCode = "SERVICE_FEE_NOT_FOUND";
    public const string AccountNotAssignableCode = "ACCOUNT_NOT_ASSIGNABLE";
    public const string AccountAlreadyAssignedCode = "ACCOUNT_ALREADY_ASSIGNED";

    /// <summary>Khu không có, hoặc là khu của người khác: cùng một câu, không để lộ là có khu đó (mục 17.2).</summary>
    public static BusinessRuleException PropertyNotFound() =>
        new(BusinessRuleKind.NotFound, PropertyNotFoundCode, "Không tìm thấy nhà trọ này.");

    public static BusinessRuleException PropertyUnderMaintenance() =>
        new(BusinessRuleKind.Forbidden, PropertyUnderMaintenanceCode, "Nhà trọ đang bảo trì, liên hệ quản trị.");

    public static BusinessRuleException PropertyCodeTaken() =>
        new(BusinessRuleKind.Conflict, PropertyCodeTakenCode, "Mã ngắn này đã dùng cho nhà trọ khác.");

    public static BusinessRuleException RoomNotFound() =>
        new(BusinessRuleKind.NotFound, RoomNotFoundCode, "Không tìm thấy phòng này.");

    public static BusinessRuleException RoomCodeTaken() =>
        new(BusinessRuleKind.Conflict, RoomCodeTakenCode, "Mã phòng này đã có.");

    public static BusinessRuleException RoomOccupied() =>
        new(BusinessRuleKind.Conflict, RoomOccupiedCode, "Phòng đang thuê, chỉ đổi trạng thái khi trả phòng.");

    /// <summary>Xoá thì mất lịch sử thuê, hoá đơn, phiếu quỹ của phòng.</summary>
    public static BusinessRuleException RoomHasLeases() =>
        new(BusinessRuleKind.Conflict, RoomHasLeasesCode, "Phòng đã từng cho thuê nên không xoá được. Không dùng nữa thì đổi sang Đang sửa.");

    public static BusinessRuleException RoomNotSettled() =>
        new(BusinessRuleKind.Conflict, RoomNotSettledCode, "Phòng còn người thuê, còn nợ hoặc còn giữ cọc nên chưa xoá được.");

    /// <summary>Xoá hẳn thì mất phòng, khách, sổ quỹ của khu; khu đã có dữ liệu chỉ xoá mềm.</summary>
    public static BusinessRuleException PropertyHasData() =>
        new(BusinessRuleKind.Conflict, PropertyHasDataCode, "Nhà trọ vừa có thêm dữ liệu. Tải lại trang rồi xoá lại.");

    public static BusinessRuleException PropertyNotSettled() =>
        new(
            BusinessRuleKind.Conflict,
            PropertyNotSettledCode,
            "Nhà trọ còn phòng đang thuê, còn nợ, còn giữ cọc hoặc quỹ còn tiền nên chưa xoá được.");

    public static BusinessRuleException PropertyCodeMismatch() =>
        new(BusinessRuleKind.Invalid, PropertyCodeMismatchCode, "Mã nhà trọ gõ lại chưa đúng.");

    public static BusinessRuleException ServiceFeeNotFound() =>
        new(BusinessRuleKind.NotFound, ServiceFeeNotFoundCode, "Không tìm thấy phí dịch vụ này.");

    /// <summary>Chỉ chủ tiệm được giao thêm khu; thu ngân thì không.</summary>
    public static BusinessRuleException AccountNotAssignable() =>
        new(BusinessRuleKind.Conflict, AccountNotAssignableCode, "Chỉ giao nhà trọ được cho chủ tiệm.");

    public static BusinessRuleException AccountAlreadyAssigned() =>
        new(BusinessRuleKind.Conflict, AccountAlreadyAssignedCode, "Người này vừa được giao nhà trọ. Tải lại danh sách để xem.");

    internal static BusinessRuleException Invalid(string code, string message) => new(BusinessRuleKind.Invalid, code, message);
}
