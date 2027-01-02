using AppManagers.Shared.Common;

namespace Rental.Domain.Cashbook;

/// <summary>Lỗi của sổ quỹ khu; cùng mã với sổ quỹ rửa xe để app dùng chung câu báo (docs/design/glossary.md).</summary>
public static class CashbookErrors
{
    public const string FundNotFoundCode = "FUND_NOT_FOUND";
    public const string FundNameTakenCode = "FUND_NAME_TAKEN";
    public const string FundInactiveCode = "FUND_INACTIVE";
    public const string InvalidOpeningBalanceCode = "INVALID_OPENING_BALANCE";
    public const string InvalidStartDateCode = "INVALID_FUND_START_DATE";
    public const string FundEntryNotFoundCode = "FUND_ENTRY_NOT_FOUND";
    public const string InvalidAmountCode = "INVALID_FUND_ENTRY_AMOUNT";
    public const string InvalidTimeCode = "INVALID_FUND_ENTRY_TIME";
    public const string SameFundTransferCode = "SAME_FUND_TRANSFER";
    public const string AlreadyCancelledCode = "FUND_ENTRY_ALREADY_CANCELLED";
    public const string TransferBetweenPropertiesCode = "TRANSFER_BETWEEN_PROPERTIES";
    public const string CounterpartPropertyDeletedCode = "COUNTERPART_PROPERTY_DELETED";
    public const string DepositSettledCode = "DEPOSIT_SETTLED";
    public const string EntryOfDeletedRoomCode = "FUND_ENTRY_OF_DELETED_ROOM";
    public const string RentRefundOfMoveOutCode = "RENT_REFUND_OF_MOVE_OUT";

    /// <summary>Quỹ không có, hoặc là quỹ của khu khác: cùng một câu (mục 17.2).</summary>
    public static BusinessRuleException FundNotFound() =>
        new(BusinessRuleKind.NotFound, FundNotFoundCode, "Không có quỹ này.");

    public static BusinessRuleException FundNameTaken() =>
        new(BusinessRuleKind.Conflict, FundNameTakenCode, "Đã có quỹ hoặc tài khoản cùng tên.");

    public static BusinessRuleException FundInactive() =>
        new(BusinessRuleKind.Conflict, FundInactiveCode, "Quỹ này đã ngừng dùng. Hãy chọn quỹ đang dùng.");

    public static BusinessRuleException InvalidOpeningBalance() =>
        new(BusinessRuleKind.Invalid, InvalidOpeningBalanceCode, "Số dư ban đầu quá lớn.");

    public static BusinessRuleException InvalidStartDate() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidStartDateCode,
            "Ngày bắt đầu không được ở tương lai hoặc sau giao dịch đầu tiên của quỹ.");

    public static BusinessRuleException FundEntryNotFound() =>
        new(BusinessRuleKind.NotFound, FundEntryNotFoundCode, "Không có phiếu này.");

    public static BusinessRuleException InvalidAmount() =>
        new(BusinessRuleKind.Invalid, InvalidAmountCode, "Số tiền phải là số nguyên lớn hơn 0.");

    public static BusinessRuleException InvalidTime(DateOnly fundStartDate) =>
        new(
            BusinessRuleKind.Invalid,
            InvalidTimeCode,
            $"Thời gian không được ở tương lai hoặc trước ngày bắt đầu của quỹ ({fundStartDate:dd/MM/yyyy}).");

    public static BusinessRuleException SameFundTransfer() =>
        new(BusinessRuleKind.Invalid, SameFundTransferCode, "Hai quỹ phải khác nhau.");

    public static BusinessRuleException AlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, AlreadyCancelledCode, "Phiếu này đã được huỷ.");

    /// <summary>Huỷ thì phòng lại còn nợ hoặc còn cọc mà không mở ra được nữa.</summary>
    public static BusinessRuleException EntryOfDeletedRoom() =>
        new(BusinessRuleKind.Conflict, EntryOfDeletedRoomCode, "Phiếu thuộc phòng đã xoá nên không huỷ được.");

    /// <summary>Huỷ một đầu là huỷ cả phiếu của khu kia, nên chỉ cấp cao nhất làm (mục 17.2, 17.9).</summary>
    public static BusinessRuleException TransferBetweenProperties() =>
        new(BusinessRuleKind.Forbidden, TransferBetweenPropertiesCode, "Phiếu chuyển quỹ với nhà trọ khác, chỉ quản trị huỷ được.");

    /// <summary>Cọc đang giữ không được âm (17.5 quy tắc 19, 20).</summary>
    public static BusinessRuleException DepositSettled() =>
        new(BusinessRuleKind.Conflict, DepositSettledCode, "Tiền cọc này đã trừ nợ hoặc trả lại khách lúc trả phòng. Huỷ trả phòng trước.");

    /// <summary>Huỷ riêng thì hoá đơn cuối thành thu dư (17.5 quy tắc 21).</summary>
    public static BusinessRuleException RentRefundOfMoveOut() =>
        new(BusinessRuleKind.Conflict, RentRefundOfMoveOutCode, "Phiếu này đi cùng lần trả phòng. Mở phòng và chọn Huỷ trả phòng để huỷ cùng lúc.");

    /// <summary>Huỷ một đầu thì phải huỷ cả đầu kia; khu trong Thùng rác không ghi được, khôi phục lại thì hai quỹ sẽ lệch.</summary>
    public static BusinessRuleException CounterpartPropertyDeleted() =>
        new(
            BusinessRuleKind.Conflict,
            CounterpartPropertyDeletedCode,
            "Phiếu này chuyển tiền với nhà trọ đang trong Thùng rác. Khôi phục hoặc xoá hẳn nhà trọ đó rồi huỷ phiếu.");
}
