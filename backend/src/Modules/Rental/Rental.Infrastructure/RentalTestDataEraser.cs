using AppManagers.Infrastructure.Persistence;
using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Records;
using Microsoft.EntityFrameworkCore;
using Rental.Domain.Billing;
using Rental.Domain.Cashbook;
using Rental.Domain.Leasing;
using Rental.Domain.Properties;
using Rental.Domain.Trash;

namespace Rental.Infrastructure;

/// <summary>
/// Dữ liệu thử của phòng trọ: hợp đồng, chỉ số, hoá đơn, giao dịch quỹ. Giữ khu, phòng, khách thuê, phí dịch vụ, quỹ, việc giao khu và
/// nhật ký; phòng đang thuê về Trống. Thêm bảng chứng từ thì thêm vào danh sách ở đây. Cần tài khoản chủ cơ sở dữ liệu: app không có quyền TRUNCATE.
/// </summary>
internal sealed class RentalTestDataEraser(AppDbContext dbContext, TimeProvider timeProvider) : ITestDataEraser
{
    public string ModuleName => "rental";

    public string ResetAction => "RESET_RENTAL_TEST_DATA";

    private static readonly Type[] ErasedEntities = 
    [
        typeof(Lease), typeof(LeaseOccupant), typeof(LeaseServiceFee), typeof(MeterReading),
        typeof(FundEntry), typeof(Bill), typeof(BillLine), typeof(BillAllocation), typeof(DepositDeduction),
        typeof(RentalPurgedRow),
    ];

    private static readonly string[] CodeSuffixes =
        [FundEntry.ReceiptCodeSuffix, FundEntry.PaymentCodeSuffix, FundEntry.TransferCodeSuffix, Bill.CodeSuffix];

    public async Task<IReadOnlyList<string>> ListCodePrefixesAsync(CancellationToken cancellationToken)
    {
        var propertyCodes = await dbContext.Set<Property>().Select(property => property.Code).ToListAsync(cancellationToken);
        var prefixes = propertyCodes.SelectMany(code => CodeSuffixes.Select(suffix => FundEntry.CodePrefixOf(code, suffix))).ToList();

        // Bộ đếm của khu chỉ có từ phiếu đầu tiên
        return await dbContext.Set<Counter>()
            .Where(counter => prefixes.Contains(counter.Prefix))
            .Select(counter => counter.Prefix)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<string, long>> CountAsync(CancellationToken cancellationToken)
    {
        var rows = new Dictionary<string, long>(StringComparer.Ordinal);
        foreach (var table in Tables())
        {
            // Tên bảng lấy từ model EF, không từ người nhập, nên ghép thẳng vào câu SQL được
            var countRows = "SELECT count(*) AS \"Value\" FROM " + table;
            rows[table] = (await dbContext.Database.SqlQueryRaw<long>(countRows).ToListAsync(cancellationToken))[0];
        }

        return rows;
    }

    public async Task<IReadOnlyDictionary<string, long>> EraseAsync(DateOnly today, CancellationToken cancellationToken)
    {
        // Khoá trước khi đếm để số dòng ghi nhật ký đúng bằng số dòng bị xoá
        var tables = string.Join(", ", Tables());
        var lockTables = "LOCK TABLE " + tables + " IN ACCESS EXCLUSIVE MODE";
        await dbContext.Database.ExecuteSqlRawAsync(lockTables, cancellationToken);
        var erasedRows = await CountAsync(cancellationToken);

        // Không CASCADE, không RESTART IDENTITY: cùng lý do với CarWashTestDataEraser
        var truncate = "TRUNCATE TABLE " + tables;
        await dbContext.Database.ExecuteSqlRawAsync(truncate, cancellationToken);

        // Hoá đơn, phiếu vừa xoá thì lần xoá của chúng trong Thùng rác không còn gì
        await dbContext.Set<RentalTrashEntry>()
            .Where(entry => entry.Kind == RentalTrashKind.Bill || entry.Kind == RentalTrashKind.FundEntry)
            .ExecuteDeleteAsync(cancellationToken);

        var now = timeProvider.GetUtcNow();
        await dbContext.Set<Fund>().ExecuteUpdateAsync(
            setters => setters
                .SetProperty(fund => fund.OpeningBalance, 0L)
                .SetProperty(fund => fund.StartDate, today)
                .SetProperty(fund => fund.UpdatedAt, now),
            cancellationToken);

        // Không còn hợp đồng thì phòng phải cho thuê lại được
        await dbContext.Set<Room>()
            .Where(room => room.Status == RoomStatus.Occupied)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(room => room.Status, RoomStatus.Vacant).SetProperty(room => room.UpdatedAt, now), cancellationToken);
        return erasedRows;
    }

    // Tên có schema: bảng rửa xe trùng tên (public.fund_entries) không bị xoá nhầm
    private IEnumerable<string> Tables() =>
        ErasedEntities.Select(entity => DatabaseTables.QualifiedName(
            dbContext.Model.FindEntityType(entity) ?? throw new InvalidOperationException($"{entity.Name} chưa có trong AppDbContext.")));
}
