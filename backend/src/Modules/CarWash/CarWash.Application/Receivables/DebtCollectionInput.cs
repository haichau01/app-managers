using System.Diagnostics;
using CarWash.Domain.Receivables;

namespace CarWash.Application.Receivables;

/// <summary>
/// Form M22. <see cref="Received"/> là tiền mặt khách đưa hoặc số tiền chuyển. <see cref="FundId"/> là tài khoản chọn thêm khi
/// chuyển khoản. <see cref="OrderId"/> chỉ có khi trừ vào một hoá đơn.
/// </summary>
public sealed record DebtCollectionInput(
    string IdempotencyKey,
    long CustomerId,
    long PaymentMethodId,
    long? FundId,
    long Received,
    string AllocationMode,
    long? OrderId);

/// <summary>Phiếu thu nợ vừa ghi hoặc đã ghi từ lần gửi trước cùng mã chống trùng.</summary>
public sealed record DebtReceiptResult(long Id, string Code, long Amount, long ChangeAmount);

/// <summary>Cách trừ ở M22 như API nhận (từ vựng, phần "Giá trị enum").</summary>
public static class AllocationModes
{
    public const string OldestFirst = "OLDEST_FIRST";
    public const string SingleInvoice = "SINGLE_INVOICE";

    public static bool IsKnown(string mode) => mode is OldestFirst or SingleInvoice;

    internal static AllocationMode ToDomain(string mode) => mode switch
    {
        OldestFirst => Domain.Receivables.AllocationMode.OldestFirst,
        SingleInvoice => Domain.Receivables.AllocationMode.SingleInvoice,
        _ => throw new UnreachableException($"Api phải kiểm tra cách trừ {mode} bằng IsKnown trước."),
    };
}
