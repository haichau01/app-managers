using AppManagers.Shared.Common;

namespace CarWash.Domain.Cashbook;

/// <summary>Mã lỗi của quỹ, tài khoản, hình thức thanh toán (docs/design/glossary.md), câu báo theo M13, M20.</summary>
public static class CashbookErrors
{
    public const string FundNotFoundCode = "FUND_NOT_FOUND";
    public const string FundNameTakenCode = "FUND_NAME_TAKEN";
    public const string InvalidBankDetailsCode = "INVALID_BANK_DETAILS";
    public const string DefaultFundCannotBeDeactivatedCode = "DEFAULT_FUND_CANNOT_BE_DEACTIVATED";
    public const string FundUsedByPaymentMethodCode = "FUND_USED_BY_PAYMENT_METHOD";
    public const string PaymentMethodNotFoundCode = "PAYMENT_METHOD_NOT_FOUND";
    public const string PaymentMethodNameTakenCode = "PAYMENT_METHOD_NAME_TAKEN";
    public const string PaymentMethodKindLockedCode = "PAYMENT_METHOD_KIND_LOCKED";
    public const string ExpenseTypeNotFoundCode = "EXPENSE_TYPE_NOT_FOUND";
    public const string ExpenseTypeNameTakenCode = "EXPENSE_TYPE_NAME_TAKEN";
    public const string ExpenseTypeInactiveCode = "EXPENSE_TYPE_INACTIVE";
    public const string LastPaymentMethodCode = "LAST_PAYMENT_METHOD";
    public const string InvalidDefaultFundCode = "INVALID_DEFAULT_FUND";
    public const string InvalidFundStartDateCode = "INVALID_FUND_START_DATE";
    public const string InvalidOpeningBalanceCode = "INVALID_OPENING_BALANCE";
    public const string InvalidFundEntryAmountCode = "INVALID_FUND_ENTRY_AMOUNT";
    public const string InvalidFundEntryTimeCode = "INVALID_FUND_ENTRY_TIME";
    public const string SameFundTransferCode = "SAME_FUND_TRANSFER";
    public const string FundInactiveCode = "FUND_INACTIVE";
    public const string PaymentMethodUnavailableCode = "PAYMENT_METHOD_UNAVAILABLE";
    public const string NoReceivingAccountCode = "NO_RECEIVING_ACCOUNT";
    public const string FundEntryNotFoundCode = "FUND_ENTRY_NOT_FOUND";
    public const string FundEntryNotManualCode = "FUND_ENTRY_NOT_MANUAL";
    public const string FundEntryAlreadyCancelledCode = "FUND_ENTRY_ALREADY_CANCELLED";


    /// <summary>Tên trường kèm lỗi <see cref="FundUsedByPaymentMethodCode"/>: tên hình thức đang dùng tài khoản.</summary>
    public const string PaymentMethodNameDetail = "paymentMethodName";

    public static BusinessRuleException FundNotFound() =>
        new(BusinessRuleKind.NotFound, FundNotFoundCode, "Không có tài khoản này.");

    public static BusinessRuleException FundNameTaken() =>
        new(BusinessRuleKind.Conflict, FundNameTakenCode, "Đã có quỹ hoặc tài khoản cùng tên.");

    public static BusinessRuleException InvalidBankDetails() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidBankDetailsCode,
            $"Tên ngân hàng tối đa {Fund.MaxBankNameLength} ký tự, số tài khoản tối đa {Fund.MaxAccountNumberLength} ký tự.");

    public static BusinessRuleException DefaultFundCannotBeDeactivated() =>
        new(
            BusinessRuleKind.Conflict,
            DefaultFundCannotBeDeactivatedCode,
            "Đây là tài khoản mặc định. Hãy đặt tài khoản khác làm mặc định trước khi ngừng dùng.");

    public static BusinessRuleException FundUsedByPaymentMethod(string paymentMethodName) =>
        new(
            BusinessRuleKind.Conflict,
            FundUsedByPaymentMethodCode,
            $"Hình thức \"{paymentMethodName}\" đang nhận tiền vào tài khoản này. Hãy đổi tài khoản của hình thức đó trước.",
            new Dictionary<string, object?> { [PaymentMethodNameDetail] = paymentMethodName });

    public static BusinessRuleException PaymentMethodNotFound() =>
        new(BusinessRuleKind.NotFound, PaymentMethodNotFoundCode, "Không có hình thức thanh toán này.");

    public static BusinessRuleException PaymentMethodNameTaken() =>
        new(BusinessRuleKind.Conflict, PaymentMethodNameTakenCode, "Đã có hình thức thanh toán cùng tên.");

    public static BusinessRuleException PaymentMethodKindLocked() =>
        new(BusinessRuleKind.Conflict, PaymentMethodKindLockedCode, "Hình thức đã dùng để thu tiền nên không đổi loại được.");

    public static BusinessRuleException ExpenseTypeNotFound() =>
        new(BusinessRuleKind.NotFound, ExpenseTypeNotFoundCode, "Không có loại chi này.");

    public static BusinessRuleException ExpenseTypeNameTaken() =>
        new(BusinessRuleKind.Conflict, ExpenseTypeNameTakenCode, "Đã có loại chi cùng tên.");

    public static BusinessRuleException ExpenseTypeInactive() =>
        new(BusinessRuleKind.Conflict, ExpenseTypeInactiveCode, "Loại chi này đã ngừng dùng. Hãy chọn loại chi khác.");

    public static BusinessRuleException LastPaymentMethod() =>
        new(BusinessRuleKind.Conflict, LastPaymentMethodCode, "Phải còn ít nhất một hình thức thanh toán đang dùng.");

    public static BusinessRuleException InvalidStartDate() =>
        new(
            BusinessRuleKind.Invalid,
            InvalidFundStartDateCode,
            "Ngày bắt đầu không được ở tương lai hoặc sau giao dịch đầu tiên của quỹ.");

    public static BusinessRuleException InvalidOpeningBalance() =>
        new(BusinessRuleKind.Invalid, InvalidOpeningBalanceCode, "Số dư ban đầu quá lớn.");

    public static BusinessRuleException InvalidFundEntryAmount() =>
        new(BusinessRuleKind.Invalid, InvalidFundEntryAmountCode, "Số tiền phải là số nguyên lớn hơn 0.");

    public static BusinessRuleException InvalidFundEntryTime(DateOnly fundStartDate) =>
        new(
            BusinessRuleKind.Invalid,
            InvalidFundEntryTimeCode,
            $"Thời gian không được ở tương lai hoặc trước ngày bắt đầu của quỹ ({fundStartDate:dd/MM/yyyy}).");

    public static BusinessRuleException SameFundTransfer() =>
        new(BusinessRuleKind.Invalid, SameFundTransferCode, "Hai quỹ phải khác nhau.");

    public static BusinessRuleException PaymentMethodUnavailable() =>
        new(BusinessRuleKind.Conflict, PaymentMethodUnavailableCode, "Hình thức hoặc tài khoản vừa ngừng dùng. Chọn lại hình thức thanh toán.");

    public static BusinessRuleException NoReceivingAccount() =>
        new(BusinessRuleKind.Invalid, NoReceivingAccountCode, "Chưa có tài khoản nhận tiền. Chọn tài khoản hoặc nhờ chủ tiệm thêm.");

    public static BusinessRuleException FundInactive() =>
        new(BusinessRuleKind.Conflict, FundInactiveCode, "Quỹ này đã ngừng dùng. Hãy chọn quỹ đang dùng.");

    public static BusinessRuleException FundEntryNotFound() =>
        new(BusinessRuleKind.NotFound, FundEntryNotFoundCode, "Không có phiếu này.");

    public static BusinessRuleException FundEntryNotManual() =>
        new(
            BusinessRuleKind.Conflict,
            FundEntryNotManualCode,
            "Phiếu tự tạo từ hoá đơn, thu nợ hoặc phiếu nhập. Muốn huỷ, hãy huỷ chứng từ đó.");

    public static BusinessRuleException FundEntryAlreadyCancelled() =>
        new(BusinessRuleKind.Conflict, FundEntryAlreadyCancelledCode, "Phiếu này đã được huỷ.");

    public static BusinessRuleException InvalidDefaultFund() =>
        new(BusinessRuleKind.Invalid, InvalidDefaultFundCode, "Chọn một tài khoản đang dùng để nhận tiền.");
}
