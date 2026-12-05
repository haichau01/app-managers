using AppManagers.Shared.Common;

namespace CarWash.Domain.Sales;

/// <summary>Quyết định của <see cref="CheckoutPolicy"/>: ghi tiếp, trả lại hoá đơn đã ghi, hoặc từ chối.</summary>
public abstract record CheckoutDecision
{
    private protected CheckoutDecision()
    {
    }

    public static CheckoutDecision Proceed { get; } = new ProceedCheckout();

    public static CheckoutDecision Replay(long orderId) => new ReplayCheckout(orderId);

    public static CheckoutDecision Reject(BusinessRuleException error) => new RejectCheckout(error);
}

public sealed record ProceedCheckout : CheckoutDecision;

/// <summary>Gửi lại lần thanh toán đã ghi: trả hoá đơn cũ với trạng thái hiện tại, không ghi thêm (4.3 bước 2).</summary>
public sealed record ReplayCheckout(long OrderId) : CheckoutDecision;

public sealed record RejectCheckout(BusinessRuleException Error) : CheckoutDecision;
