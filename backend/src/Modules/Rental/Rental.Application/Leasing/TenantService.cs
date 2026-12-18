using AppManagers.Shared.Abstractions;
using AppManagers.Shared.Common;
using Rental.Application.Abstractions;
using Rental.Application.Access;
using Rental.Application.Common;
using Rental.Application.Records;
using Rental.Domain.Leasing;

namespace Rental.Application.Leasing;

/// <summary>Khách thuê của một khu và ảnh CCCD (PF08, PM06, mục 17.8).</summary>
public sealed class TenantService(
    IUnitOfWork unitOfWork,
    RentalAccess access,
    ILeasingRepository leasing,
    ILeasingQueries queries,
    IRentalAuditLogger auditLogger,
    TimeProvider timeProvider)
{
    public async Task<IReadOnlyList<TenantSummary>> ListAsync(long propertyId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.ListTenantsAsync(propertyId, cancellationToken);
    }

    public async Task<TenantDetail> GetAsync(long propertyId, long tenantId, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.FindTenantAsync(propertyId, tenantId, cancellationToken) ?? throw LeasingErrors.TenantNotFound();
    }

    /// <param name="side">FRONT hoặc BACK.</param>
    public async Task<TenantDocumentFile> GetDocumentAsync(long propertyId, long tenantId, string side, CancellationToken cancellationToken)
    {
        await access.EnsureCanReadAsync(propertyId, cancellationToken);
        return await queries.FindDocumentAsync(propertyId, tenantId, ParseSide(side), cancellationToken) ?? throw LeasingErrors.DocumentNotFound();
    }

    /// <returns>Id của khách mới.</returns>
    public Task<long> CreateAsync(long propertyId, TenantInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                // Khoá khu cũng là khoá mã chống trùng: hai lần gửi chạy lần lượt, lần sau thấy khách đã ghi
                await access.LockForWriteAsync(propertyId, transactionToken);
                var idempotencyKey = input.IdempotencyKey ?? "";
                IdempotencyCheck.EnsureValidKey(idempotencyKey);
                var now = timeProvider.GetUtcNow();
                var tenant = Tenant.Create(propertyId, input.FullName ?? "", input.Phone, input.BirthDate, input.IdNumber, idempotencyKey, now);
                if (await leasing.FindTenantByIdempotencyKeyAsync(propertyId, idempotencyKey, transactionToken) is { } recorded)
                {
                    // Người ở cùng ghi chung transaction với khách, nên khách đã ghi thì phần đó cũng đã ghi
                    IdempotencyCheck.EnsureSameContent(
                        (tenant.FullName, tenant.Phone, tenant.BirthDate, tenant.IdNumber),
                        (recorded.FullName, recorded.Phone, recorded.BirthDate, recorded.IdNumber),
                        recorded.Id,
                        $"khách {recorded.FullName}");
                    return recorded.Id;
                }

                leasing.Add(tenant);

                // Lưu để có id nối vào hợp đồng và ghi nhật ký
                await unitOfWork.SaveChangesAsync(transactionToken);
                string? roomCode = null;
                if (input.CoOccupantOfLeaseId is { } leaseId)
                {
                    var (lease, room) = await leasing.FindActiveLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                    var coOccupants = await leasing.ListOccupantsAsync(leaseId, transactionToken);
                    leasing.Add(lease.AddOccupant(tenant.Id, coOccupants.Count, now));
                    roomCode = room.Code;
                }

                var values = new { tenant.FullName, tenant.Phone, tenant.BirthDate, RoomCode = roomCode };
                auditLogger.Log(propertyId, RentalAudit.CreateTenant, RentalAudit.TenantsTable, tenant.Id, null, values);
                return tenant.Id;
            },
            cancellationToken);

    public Task UpdateAsync(long propertyId, long tenantId, TenantInput input, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var tenant = await GetForWriteAsync(propertyId, tenantId, transactionToken);
                var before = TenantValues.Of(tenant);
                var idNumberBefore = tenant.IdNumber;

                tenant.Update(input.FullName ?? "", input.Phone, input.BirthDate, input.IdNumber, timeProvider.GetUtcNow());

                // Mục 17.8: nhật ký chỉ ghi là đã đổi số CCCD, không ghi số
                var after = TenantValues.Of(tenant) with { IsIdNumberChanged = tenant.IdNumber != idNumberBefore };
                if (before != after)
                {
                    auditLogger.Log(propertyId, RentalAudit.UpdateTenant, RentalAudit.TenantsTable, tenantId, before, after);
                }
            },
            cancellationToken);

    /// <summary>Thêm ảnh, hoặc thay ảnh cũ của mặt đó.</summary>
    public Task SaveDocumentAsync(long propertyId, long tenantId, string side, byte[] content, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var tenant = await GetForWriteAsync(propertyId, tenantId, transactionToken);
                var documentSide = ParseSide(side);
                var now = timeProvider.GetUtcNow();
                if (await leasing.FindDocumentAsync(tenantId, documentSide, transactionToken) is { } document)
                {
                    document.Replace(content, now);
                }
                else
                {
                    leasing.Add(TenantDocument.Create(tenantId, documentSide, content, now));
                }

                var values = new { tenant.FullName, Side = documentSide };
                auditLogger.Log(propertyId, RentalAudit.SaveTenantDocument, RentalAudit.TenantsTable, tenantId, null, values);
            },
            cancellationToken);

    /// <summary>Xoá hẳn ảnh CCCD hai mặt của khách không còn ở phòng nào; chỉ cấp cao nhất (API chặn). Xoá lại lần nữa thì không làm gì.</summary>
    public Task DeleteDocumentsAsync(long propertyId, long tenantId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var tenant = await GetForWriteAsync(propertyId, tenantId, transactionToken);
                if (await leasing.IsInRoomAsync(tenantId, transactionToken))
                {
                    throw LeasingErrors.TenantInRoom();
                }

                var documents = await leasing.ListDocumentsAsync(tenantId, transactionToken);
                foreach (var document in documents)
                {
                    leasing.Remove(document);
                }

                if (documents.Count > 0)
                {
                    auditLogger.Log(
                        propertyId, RentalAudit.DeleteTenantDocuments, RentalAudit.TenantsTable, tenantId, new { tenant.FullName }, null);
                }
            },
            cancellationToken);

    /// <summary>Người này không ở phòng nữa; hồ sơ khách vẫn giữ để tra cứu (mục 17.8).</summary>
    public Task RemoveOccupantAsync(long propertyId, long leaseId, long tenantId, CancellationToken cancellationToken) =>
        unitOfWork.RunInTransactionAsync(
            async transactionToken =>
            {
                await access.LockForWriteAsync(propertyId, transactionToken);
                var (_, room) = await leasing.FindActiveLeaseAsync(propertyId, leaseId, transactionToken) ?? throw LeasingErrors.LeaseNotFound();
                var tenant = await GetForWriteAsync(propertyId, tenantId, transactionToken);
                var occupant = (await leasing.ListOccupantsAsync(leaseId, transactionToken)).SingleOrDefault(row => row.TenantId == tenantId)
                    ?? throw LeasingErrors.TenantNotFound();
                leasing.Remove(occupant);
                var values = new { tenant.FullName, RoomCode = room.Code };
                auditLogger.Log(propertyId, RentalAudit.RemoveOccupant, RentalAudit.TenantsTable, tenantId, null, values);
            },
            cancellationToken);

    private async Task<Tenant> GetForWriteAsync(long propertyId, long tenantId, CancellationToken cancellationToken) =>
        await leasing.FindTenantAsync(propertyId, tenantId, cancellationToken) ?? throw LeasingErrors.TenantNotFound();

    private static DocumentSide ParseSide(string side) => EnumNames.Parse<DocumentSide>(side, "mặt CCCD");

    private sealed record TenantValues(string FullName, string? Phone, DateOnly? BirthDate, bool IsIdNumberChanged)
    {
        public static TenantValues Of(Tenant tenant) => new(tenant.FullName, tenant.Phone, tenant.BirthDate, IsIdNumberChanged: false);
    }
}
