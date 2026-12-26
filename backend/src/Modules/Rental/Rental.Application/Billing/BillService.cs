using System.Globalization;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Common;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;

namespace Rental.Application.Billing;

/// <summary>
/// Chốt chỉ số và hoá đơn tháng (PF03, PF04, PF12, PF15, PF20; PM08–PM10). Chỉ số và hoá đơn của mọi phòng gửi lên ghi trong một
/// transaction: một phòng sai thì không ghi phòng nào. Mỗi hợp đồng một hoá đơn chưa huỷ mỗi kỳ, nên gửi lại không ghi hai lần.
/// </summary>
public sealed class BillService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    IBillingRepository billing,
    IBillingQueries queries,
    IPropertyQueries properties,
    ICodeGenerator codeGenerator,
    ICurrentUser currentUser,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<MeterSheet> GetMeterSheetAsync(long propertyId, string? periodText, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        var period = ParsePeriod(periodText);
        var property = await properties.FindAsync(propertyId, cancellationToken) ?? throw RentalErrors.PropertyNotFound();
        var rows = await queries.ListMeterSheetRowsAsync(propertyId, period, ReadOnOf(period), cancellationToken);
        return new MeterSheet(period.ToString(), property.ElectricityPrice, property.WaterPricing, property.WaterPrice, rows);
    }

    public async Task<IReadOnlyList<BillListItem>> ListAsync(long propertyId, string? periodText, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListBillsAsync(propertyId, ParsePeriod(periodText), cancellationToken);
    }

    public async Task<BillDetail> GetAsync(long propertyId, long billId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.FindBillAsync(propertyId, billId, cancellationToken) ?? throw BillingErrors.BillNotFound();
    }

    /// <summary>Lưu chỉ số và tạo hoá đơn cho đúng các hợp đồng gửi lên; hợp đồng đã có hoá đơn cùng chỉ số thì trả lại hoá đơn đó.</summary>
    public Task<IReadOnlyList<BillReference>> CreateAsync(long propertyId, NewBillsInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var period = ParsePeriod(input.Period);
                var inputs = (input.Readings ?? []).ToLookup(reading => reading.LeaseId);
                var leaseIds = inputs.Select(group => group.Key).ToList();
                var leases = await ListBillableLeasesAsync(propertyId, leaseIds, period, transactionToken);
                var readings = (await billing.ListReadingsAsync(leaseIds, transactionToken)).ToLookup(reading => reading.LeaseId);
                var billsFromPeriod = await billing.ListActiveBillsFromAsync(leaseIds, period, transactionToken);
                var bills = billsFromPeriod.Where(bill => bill.Period == period.FirstDay).ToDictionary(bill => bill.LeaseId);
                var lockedLeaseIds = billsFromPeriod.Select(bill => bill.LeaseId).ToHashSet();
                var now = timeProvider.GetUtcNow();
                var unbilled = new List<(Lease Lease, MonthlyReading Reading)>();
                foreach (var row in leases)
                {
                    var readingsOfLease = readings[row.Lease.Id].ToList();
                    var current = Record(property, row.Lease, row.RoomCode, period, readingsOfLease, inputs[row.Lease.Id].First(), lockedLeaseIds, now);
                    if (!bills.ContainsKey(row.Lease.Id))
                    {
                        var previous = MonthlyReading.PreviousOf(period, readingsOfLease);
                        unbilled.Add((row.Lease, new MonthlyReading(period, row.RoomCode, previous, current)));
                    }
                }

                // Lưu để hoá đơn có id của lần chốt
                await unitOfWork.SaveChangesAsync(transactionToken);
                foreach (var created in await AddBillsAsync(property, unbilled, now, transactionToken))
                {
                    bills.Add(created.LeaseId, created);
                }

                return (IReadOnlyList<BillReference>)
                    [.. leases.Select(row => bills[row.Lease.Id]).Select(bill => new BillReference(bill.Id, bill.Code))];
            },
            cancellationToken);

    /// <summary>Tính đúng như lúc tạo hoá đơn nhưng không ghi gì, để app cho xem trước. Mọi đối tượng tạo ở đây không thêm vào repository.</summary>
    public Task<IReadOnlyList<BillPreview>> PreviewAsync(long propertyId, NewBillsInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                var property = await access.LockForWriteAsync(propertyId, transactionToken);
                var period = ParsePeriod(input.Period);
                var inputs = (input.Readings ?? []).ToLookup(reading => reading.LeaseId);
                var leaseIds = inputs.Select(group => group.Key).ToList();
                var leases = await ListBillableLeasesAsync(propertyId, leaseIds, period, transactionToken);
                var readings = (await billing.ListReadingsAsync(leaseIds, transactionToken)).ToLookup(reading => reading.LeaseId);
                var fees = await billing.ListActiveServiceFeesAsync(leaseIds, transactionToken);
                var now = timeProvider.GetUtcNow();
                return (IReadOnlyList<BillPreview>)
                [
                    .. leases.Select(row =>
                    {
                        var (electricity, water) = MeterInputsOf(inputs[row.Lease.Id].First());
                        var current = MeterReading.CreatePeriodic(
                            row.Lease, period.FirstDay, ReadOnOf(period), property.WaterPricing, electricity, water, now);
                        var previous = MonthlyReading.PreviousOf(period, readings[row.Lease.Id].ToList());
                        var bill = Bill.CreateMonthly(
                            code: "",
                            property,
                            row.Lease,
                            new MonthlyReading(period, row.RoomCode, previous, current),
                            [.. fees[row.Lease.Id]],
                            CurrentUserId(),
                            now);
                        return new BillPreview(row.Lease.Id, row.RoomCode, [.. bill.Lines.Select(BillLineView.Of)], bill.TotalAmount);
                    }),
                ];
            },
            cancellationToken);

    /// <summary>Khoản cộng, khoản trừ của hoá đơn chưa huỷ (mục 17.3 bước 2).</summary>
    public Task SetAdjustmentsAsync(long propertyId, long billId, BillAdjustmentsInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var (bill, roomCode) = await billing.FindBillAsync(propertyId, billId, transactionToken) ?? throw BillingErrors.BillNotFound();
                var before = BillValues.Of(bill, roomCode);

                var adjustments = (input.Adjustments ?? []).Select(adjustment => adjustment.ToAdjustment()).ToList();
                billing.RemoveLines([.. bill.Adjustments]);
                bill.SetAdjustments(adjustments, await billing.SumPaidAsync(billId, transactionToken), timeProvider.GetUtcNow());

                var after = BillValues.Of(bill, roomCode);
                if (before != after)
                {
                    // Lưu là thay cả danh sách: không ghi đè khoản máy khác vừa thêm. Gửi lại đúng danh sách đã lưu thì không tới đây
                    if (input.TotalAmount != before.TotalAmount)
                    {
                        throw BillingErrors.BillChanged();
                    }

                    auditLogger.Log(propertyId, RentalAudit.UpdateBill, RentalAudit.BillsTable, billId, before, after);
                }
            },
            cancellationToken);

    /// <summary>Huỷ giữ lại hoá đơn và chỉ số; sau đó sửa chỉ số, tạo lại hoá đơn cùng kỳ được (17.5 quy tắc 15).</summary>
    public Task CancelAsync(long propertyId, long billId, string? reason, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var (bill, roomCode) = await billing.FindBillAsync(propertyId, billId, transactionToken) ?? throw BillingErrors.BillNotFound();
                if (await billing.FindFinalBillAsync(bill.LeaseId, transactionToken) is { } final)
                {
                    throw final.Bill.Id == billId ? BillingErrors.FinalBill() : BillingErrors.BillOfEndedLease();
                }

                bill.Cancel(CurrentUserId(), reason, await billing.SumPaidAsync(billId, transactionToken), timeProvider.GetUtcNow());
                auditLogger.Log(
                    propertyId,
                    RentalAudit.CancelBill,
                    RentalAudit.BillsTable,
                    billId,
                    new { bill.Code, Status = BillStatus.Active },
                    new { bill.Code, RoomCode = roomCode, bill.TotalAmount, bill.Status, bill.CancelReason });
            },
            cancellationToken);

    private async Task<IReadOnlyList<(Lease Lease, string RoomCode)>> ListBillableLeasesAsync(
        long propertyId, List<long> leaseIds, BillingPeriod period, CancellationToken cancellationToken)
    {
        var leases = await billing.ListActiveLeasesAsync(propertyId, leaseIds, cancellationToken);
        return leases.Count == 0 || leases.Count != leaseIds.Count || leases.Any(row => row.Lease.StartDate > ReadOnOf(period))
            ? throw LeasingErrors.LeaseNotFound()
            : leases;
    }

    private static (MeterInput Electricity, MeterInput Water) MeterInputsOf(LeaseReadingInput input) =>
        ((input.Electricity ?? throw LeasingErrors.InvalidMeterReading()).ToInput(), input.Water?.ToInput() ?? new MeterInput(null, null, null));

    /// <returns>Lần chốt của kỳ, mới hoặc đã sửa.</returns>
    private MeterReading Record(
        Property property,
        Lease lease,
        string roomCode,
        BillingPeriod period,
        IEnumerable<MeterReading> readingsOfLease,
        LeaseReadingInput input,
        HashSet<long> lockedLeaseIds,
        DateTimeOffset now)
    {
        var (electricity, water) = MeterInputsOf(input);
        var recorded = readingsOfLease.SingleOrDefault(reading => reading.Period == period.FirstDay);
        if (recorded is not null && recorded.HasSameNumbers(property.WaterPricing, electricity, water))
        {
            return recorded;
        }

        // Số của kỳ này là số cũ của kỳ sau, nên kỳ sau đã có hoá đơn thì không đổi được; huỷ hoá đơn đó thì đổi được (17.5 quy tắc 15)
        if (lockedLeaseIds.Contains(lease.Id))
        {
            throw BillingErrors.MeterReadingLocked(roomCode);
        }

        if (recorded is not null)
        {
            recorded.CorrectPeriodic(ReadOnOf(period), property.WaterPricing, electricity, water, now);
            return recorded;
        }

        var reading = MeterReading.CreatePeriodic(lease, period.FirstDay, ReadOnOf(period), property.WaterPricing, electricity, water, now);
        billing.Add(reading);
        return reading;
    }

    private async Task<IReadOnlyList<Bill>> AddBillsAsync(
        Property property, List<(Lease Lease, MonthlyReading Reading)> unbilled, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (unbilled.Count == 0)
        {
            return [];
        }

        var fees = await billing.ListActiveServiceFeesAsync([.. unbilled.Select(row => row.Lease.Id)], cancellationToken);
        var prefix = FundEntry.CodePrefixOf(property.Code, Bill.CodeSuffix);
        await codeGenerator.RegisterAsync([prefix], cancellationToken);
        var codes = await codeGenerator.IssueAsync([.. Enumerable.Repeat(prefix, unbilled.Count)], cancellationToken);
        var bills = unbilled
            .Select((row, index) => Bill.CreateMonthly(
                codes[index], property, row.Lease, row.Reading, [.. fees[row.Lease.Id]], CurrentUserId(), now))
            .ToList();
        foreach (var bill in bills)
        {
            billing.Add(bill);
        }

        // Lưu để có id ghi vào nhật ký và trả cho app
        await unitOfWork.SaveChangesAsync(cancellationToken);
        foreach (var (bill, (_, reading)) in bills.Zip(unbilled))
        {
            var values = new
            {
                bill.Code,
                reading.RoomCode,
                Period = reading.Period.ToString(),
                reading.Current.ElectricityReading,
                reading.Current.WaterReading,
                bill.TotalAmount,
            };
            auditLogger.Log(property.Id, RentalAudit.CreateBill, RentalAudit.BillsTable, bill.Id, null, values);
        }

        return bills;
    }

    private BillingPeriod ParsePeriod(string? text) => BillingPeriod.Parse(text, Today());

    // Chốt muộn sang tháng sau thì vẫn ghi là ngày cuối kỳ
    private DateOnly ReadOnOf(BillingPeriod period) => Today() < period.LastDay ? Today() : period.LastDay;

    private DateOnly Today() => VietnamClock.DateOf(timeProvider.GetUtcNow());

    private long CurrentUserId() => currentUser.UserId ?? throw new InvalidOperationException("Hoá đơn chỉ ghi từ app khi đã đăng nhập.");

    private sealed record BillValues(string Code, string RoomCode, string Adjustments, long TotalAmount)
    {
        private static readonly NumberFormatInfo VietnameseNumbers = new() { NumberGroupSeparator = "." };

        public static BillValues Of(Bill bill, string roomCode) => new(
            bill.Code,
            roomCode,
            string.Join(", ", bill.Adjustments.Select(line => $"{line.Description} {line.SignedAmount.ToString("#,##0đ", VietnameseNumbers)}")),
            bill.TotalAmount);
    }
}
