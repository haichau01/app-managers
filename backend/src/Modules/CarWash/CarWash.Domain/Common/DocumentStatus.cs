namespace CarWash.Domain.Common;

/// <summary>Trạng thái của phiếu: giao dịch quỹ, phiếu thu nợ, phiếu kho. Phiếu không xoá, chỉ huỷ.</summary>
public enum DocumentStatus
{
    Active,
    Cancelled,
}
