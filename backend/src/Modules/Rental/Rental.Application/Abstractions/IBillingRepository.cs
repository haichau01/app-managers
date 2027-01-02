using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Application.Abstractions;

/// <summary>Nạp để chốt chỉ số, ghi hoá đơn; gọi sau khi đã khoá khu. Phần đọc ở <see cref="IBillingQueries"/>.</summary>
public interface IBillingRepository
{
    /// <summary>Hợp đồng còn hiệu lực của đúng khu này trong số các id, xếp theo mã phòng.</summary>
    Task<IReadOnlyList<(Lease Lease, string RoomCode)>> ListActiveLeasesAsync(
        long propertyId, IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken);

    /// <summary>Mọi lần chốt của các hợp đồng.</summary>
    Task<IReadOnlyList<MeterReading>> ListReadingsAsync(IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken);

    /// <summary>Hoá đơn chưa huỷ từ kỳ này trở đi.</summary>
    Task<IReadOnlyList<Bill>> ListActiveBillsFromAsync(
        IReadOnlyCollection<long> leaseIds, BillingPeriod period, CancellationToken cancellationToken);

    /// <summary>Phí khu còn dùng, theo từng hợp đồng áp dụng. Phí đã ngừng dùng thì không tính vào hoá đơn mới.</summary>
    Task<ILookup<long, ServiceFee>> ListActiveServiceFeesAsync(IReadOnlyCollection<long> leaseIds, CancellationToken cancellationToken);

    /// <summary>Hoá đơn của đúng khu này, kèm các dòng và mã phòng.</summary>
    Task<(Bill Bill, string RoomCode)?> FindBillAsync(long propertyId, long billId, CancellationToken cancellationToken);

    /// <summary>Hoá đơn của đúng khu này kể cả trong Thùng rác, mã phòng và hợp đồng (PF26).</summary>
    Task<(Bill Bill, string RoomCode, Lease Lease)?> FindBillIncludingDeletedAsync(long propertyId, long billId, CancellationToken cancellationToken);

    /// <summary>Phiếu quỹ chưa huỷ của hoá đơn, kèm các phần trả vào từng hoá đơn, kể cả phiếu trong Thùng rác (PF26).</summary>
    Task<IReadOnlyList<FundEntry>> ListFundEntriesOfBillAsync(long billId, CancellationToken cancellationToken);

    /// <summary>Hoá đơn cuối chưa huỷ của hợp đồng và lần chốt lúc trả phòng; null khi hợp đồng chưa trả phòng.</summary>
    Task<(Bill Bill, MeterReading Reading)?> FindFinalBillAsync(long leaseId, CancellationToken cancellationToken);

    Task LoadLinesAsync(Bill bill, CancellationToken cancellationToken);

    /// <summary>Hoá đơn tháng mà hoá đơn cuối này đang thay thế.</summary>
    Task<Bill?> FindReplacedBillAsync(Bill finalBill, CancellationToken cancellationToken);

    Task<DepositDeduction?> FindActiveDepositDeductionAsync(long leaseId, CancellationToken cancellationToken);

    /// <summary>Đã thu và đã trừ cọc của một hoá đơn (17.5 quy tắc 12).</summary>
    Task<long> SumPaidAsync(long billId, CancellationToken cancellationToken);

    /// <summary>Các hoá đơn còn nợ của hợp đồng.</summary>
    Task<IReadOnlyList<BillDebt>> ListDebtsAsync(long leaseId, CancellationToken cancellationToken);

    /// <summary>Mã phòng của hợp đồng trong đúng khu này, kể cả hợp đồng đã kết thúc: khách trả phòng vẫn có thể còn nợ.</summary>
    Task<string?> FindRoomCodeOfLeaseAsync(long propertyId, long leaseId, CancellationToken cancellationToken);

    Task<bool> HasActiveBillAsync(long leaseId, CancellationToken cancellationToken);

    void Add(MeterReading reading);

    void Add(Bill bill);

    void Add(DepositDeduction deduction);

    void RemoveLines(IReadOnlyList<BillLine> lines);
}
