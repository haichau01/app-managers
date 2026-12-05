namespace AppManagers.Shared.Records;

/// <summary>
/// Trước và sau của một lần sửa, chỉ giữ trường đã đổi (mục 9.3, nhat_ky.truoc, sau), để màn nhật ký hiện
/// "Trường: cũ → mới" mà không lẫn trường không đổi. Tên trường viết như JSON của API (camelCase).
/// </summary>
public sealed class AuditChanges
{
    private readonly Dictionary<string, object?> _oldValues = [];
    private readonly Dictionary<string, object?> _newValues = [];

    public bool IsEmpty => _oldValues.Count == 0;

    public IReadOnlyDictionary<string, object?> OldValues => _oldValues;

    public IReadOnlyDictionary<string, object?> NewValues => _newValues;

    public AuditChanges Compare<TValue>(string field, TValue oldValue, TValue newValue)
    {
        if (!EqualityComparer<TValue>.Default.Equals(oldValue, newValue))
        {
            _oldValues[field] = oldValue;
            _newValues[field] = newValue;
        }

        return this;
    }
}
