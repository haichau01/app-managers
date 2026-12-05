using AppManagers.Shared.Records;

namespace AppManagers.UnitTests.Records;

/// <summary>Nhật ký sửa chỉ ghi trường đã đổi (M20, "Trường: cũ → mới").</summary>
public sealed class AuditChangesTests
{
    [Fact]
    public void KeepsOnlyChangedFields()
    {
        var changes = new AuditChanges()
            .Compare("name", "Rửa xe", "Rửa xe Hải Châu")
            .Compare("address", (string?)null, (string?)null)
            .Compare("phone", (string?)"0901", (string?)null);

        Assert.False(changes.IsEmpty);
        Assert.Equal(new Dictionary<string, object?> { ["name"] = "Rửa xe", ["phone"] = "0901" }, changes.OldValues);
        Assert.Equal(new Dictionary<string, object?> { ["name"] = "Rửa xe Hải Châu", ["phone"] = null }, changes.NewValues);
    }

    [Fact]
    public void IsEmptyWhenNothingChanged()
    {
        var changes = new AuditChanges().Compare("name", "Rửa xe", "Rửa xe");

        Assert.True(changes.IsEmpty);
    }
}
