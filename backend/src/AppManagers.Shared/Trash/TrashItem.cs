namespace AppManagers.Shared.Trash;

/// <summary>Một dòng ở trang Thùng rác.</summary>
/// <param name="RestorableUntil">Sau lúc này máy chủ xoá hẳn.</param>
public sealed record TrashItem(
    long Id, string Kind, string Name, DateTimeOffset DeletedAt, string? DeletedByName, DateTimeOffset RestorableUntil, long? PropertyId = null, string? PropertyName = null);
