using System.Text;

namespace Rental.Application.Leasing;

/// <param name="CoOccupantOfLeaseId">Thêm khách mới làm người ở cùng của hợp đồng này; chỉ dùng khi thêm.</param>
/// <param name="IdempotencyKey">Mã chống trùng, app sinh mỗi lần mở form; chỉ dùng khi thêm.</param>
public sealed record TenantInput(
    string? FullName, string? Phone, DateOnly? BirthDate, string? IdNumber, long? CoOccupantOfLeaseId, string? IdempotencyKey)
{
    // Mục 17.8: lỡ ghi cả record vào log thì không lộ thông tin khách
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("CoOccupantOfLeaseId = ").Append(CoOccupantOfLeaseId).Append(", IdempotencyKey = ").Append(IdempotencyKey)
            .Append(", FullName, Phone, BirthDate, IdNumber = ***");
        return true;
    }
}

/// <param name="CurrentRoomCode">Phòng đang thuê hoặc đang ở cùng; null khi không ở phòng nào.</param>
public sealed record TenantSummary(
    long Id, string FullName, string? Phone, bool HasIdNumber, bool HasFrontPhoto, bool HasBackPhoto, string? CurrentRoomCode);

/// <param name="FrontPhotoUpdatedAt">Null khi chưa có ảnh; đổi thì app tải lại ảnh.</param>
public sealed record TenantDetail(
    long Id,
    string FullName,
    string? Phone,
    DateOnly? BirthDate,
    string? IdNumber,
    DateTimeOffset? FrontPhotoUpdatedAt,
    DateTimeOffset? BackPhotoUpdatedAt)
{
    private bool PrintMembers(StringBuilder builder)
    {
        builder.Append("Id = ").Append(Id).Append(", FullName, Phone, BirthDate, IdNumber = ***");
        return true;
    }
}

public sealed record TenantDocumentFile(byte[] Content, string ContentType);
