using System.Reflection;
using AppManagers.Shared.Common;
using CarWash.Domain.Catalog;

namespace AppManagers.UnitTests.CarWash.Catalog;

public sealed class CategoryTreeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 3, 0, 0, TimeSpan.Zero);

    private const long CarWashId = 1;
    private const long OilId = 2;
    private const long MotorbikeId = 11;
    private const long CarId = 12;

    // Rửa xe (Xe máy, Ô tô), Nhớt
    private static CategoryTree SampleTree(out Dictionary<long, Category> byId)
    {
        byId = new Dictionary<long, Category>
        {
            [CarWashId] = Saved(CarWashId, "Rửa xe", parentId: null, sortOrder: 1),
            [OilId] = Saved(OilId, "Nhớt", parentId: null, sortOrder: 2),
            [MotorbikeId] = Saved(MotorbikeId, "Xe máy", CarWashId, sortOrder: 1),
            [CarId] = Saved(CarId, "Ô tô", CarWashId, sortOrder: 2),
        };
        return new CategoryTree([.. byId.Values]);
    }

    private static CategoryTree SampleTree() => SampleTree(out _);

    [Fact]
    public void NewTopLevelCategoryGoesLast()
    {
        var category = SampleTree().Add("Vá vỏ", parentId: null, Now);

        Assert.Null(category.ParentId);
        Assert.Equal(3, category.SortOrder);
    }

    [Fact]
    public void NewChildCategoryGoesLastAmongItsSiblings()
    {
        var category = SampleTree().Add("Xe tải", CarWashId, Now);

        Assert.Equal(CarWashId, category.ParentId);
        Assert.Equal(3, category.SortOrder);
    }

    [Fact]
    public void FirstChildOfAParentStartsAtOne()
    {
        var category = SampleTree().Add("Nhớt xe máy", OilId, Now);

        Assert.Equal(1, category.SortOrder);
    }

    // F39: tối đa 2 cấp
    [Fact]
    public void ChildCategoryCannotHaveChildren()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Add("Xe số", MotorbikeId, Now));

        Assert.Equal(CategoryErrors.InvalidParentCode, exception.Code);
    }

    [Fact]
    public void AddingUnderAMissingParentIsNotFound()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Add("Xe số", 999, Now));

        Assert.Equal(CategoryErrors.NotFoundCode, exception.Code);
    }

    // M10: không trùng tên cùng cha, không phân biệt hoa thường
    [Theory]
    [InlineData("Nhớt")]
    [InlineData("nhớt")]
    [InlineData("  NHỚT ")]
    public void TopLevelNameInAnyCaseIsTaken(string name)
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Add(name, parentId: null, Now));

        Assert.Equal(CategoryErrors.NameTakenCode, exception.Code);
    }

    [Fact]
    public void SameNameUnderAnotherParentIsAllowed()
    {
        var category = SampleTree().Add("Xe máy", OilId, Now);

        Assert.Equal("Xe máy", category.Name);
    }

    [Fact]
    public void NameDifferingInDiacriticsIsAllowed()
    {
        var category = SampleTree().Add("Nhot", parentId: null, Now);

        Assert.Equal("Nhot", category.Name);
    }

    [Fact]
    public void BlankNameIsRejected()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Add(" ", parentId: null, Now));

        Assert.Equal(NameRules.InvalidNameCode, exception.Code);
    }

    [Fact]
    public void RenamingOnlyTheCaseOfItsOwnNameIsAllowed()
    {
        var tree = SampleTree(out var byId);

        tree.Rename(OilId, "NHỚT", Now);

        Assert.Equal("NHỚT", byId[OilId].Name);
    }

    [Fact]
    public void RenamingToASiblingsNameIsRejected()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Rename(CarId, "xe máy", Now));

        Assert.Equal(CategoryErrors.NameTakenCode, exception.Code);
    }

    [Fact]
    public void RenamingAMissingCategoryIsNotFound()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().Rename(999, "Tên", Now));

        Assert.Equal(CategoryErrors.NotFoundCode, exception.Code);
    }

    [Fact]
    public void MovedChildGoesLastUnderItsNewParent()
    {
        var tree = SampleTree(out var byId);

        tree.MoveTo(CarId, OilId, Now);

        Assert.Equal(OilId, byId[CarId].ParentId);
        Assert.Equal(1, byId[CarId].SortOrder);
    }

    [Fact]
    public void ChildMovedToTopLevelGoesLast()
    {
        var tree = SampleTree(out var byId);

        tree.MoveTo(MotorbikeId, parentId: null, Now);

        Assert.Null(byId[MotorbikeId].ParentId);
        Assert.Equal(3, byId[MotorbikeId].SortOrder);
    }

    [Fact]
    public void TopLevelCategoryWithoutChildrenCanBecomeAChild()
    {
        var tree = SampleTree(out var byId);

        tree.MoveTo(OilId, CarWashId, Now);

        Assert.Equal(CarWashId, byId[OilId].ParentId);
    }

    // M10: danh mục đang có con không đặt làm con của danh mục khác, nếu không con của nó thành cấp 3
    [Fact]
    public void CategoryWithChildrenCannotBecomeAChild()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().MoveTo(CarWashId, OilId, Now));

        Assert.Equal(CategoryErrors.InvalidParentCode, exception.Code);
    }

    [Fact]
    public void CategoryCannotMoveUnderAChild()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().MoveTo(OilId, MotorbikeId, Now));

        Assert.Equal(CategoryErrors.InvalidParentCode, exception.Code);
    }

    [Fact]
    public void CategoryCannotBeItsOwnParent()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().MoveTo(OilId, OilId, Now));

        Assert.Equal(CategoryErrors.InvalidParentCode, exception.Code);
    }

    [Fact]
    public void MovingNextToASiblingWithTheSameNameIsRejected()
    {
        var withOtoUnderOil = new CategoryTree(TreeWith(Saved(20, "Ô TÔ", OilId, sortOrder: 1)));

        var exception = Assert.Throws<BusinessRuleException>(() => withOtoUnderOil.MoveTo(CarId, OilId, Now));

        Assert.Equal(CategoryErrors.NameTakenCode, exception.Code);
    }

    [Fact]
    public void MovingToTheSameParentChangesNothing()
    {
        var tree = SampleTree(out var byId);

        tree.MoveTo(MotorbikeId, CarWashId, Now);

        Assert.Equal(1, byId[MotorbikeId].SortOrder);
    }

    [Fact]
    public void MoveUpSwapsWithTheCategoryAbove()
    {
        var tree = SampleTree(out var byId);

        var change = tree.MoveUp(OilId, Now);

        Assert.Equal(new SortOrderChange(2, 1), change);
        Assert.Equal(1, byId[OilId].SortOrder);
        Assert.Equal(2, byId[CarWashId].SortOrder);
    }

    [Fact]
    public void MoveDownStaysWithinTheSameParent()
    {
        var tree = SampleTree(out var byId);

        tree.MoveDown(MotorbikeId, Now);

        Assert.Equal(2, byId[MotorbikeId].SortOrder);
        Assert.Equal(1, byId[CarId].SortOrder);
        Assert.Equal(1, byId[CarWashId].SortOrder);
    }

    [Fact]
    public void MoveUpAtTheTopChangesNothing()
    {
        var tree = SampleTree(out var byId);

        var change = tree.MoveUp(CarWashId, Now);

        Assert.Null(change);
        Assert.Equal(1, byId[CarWashId].SortOrder);
    }

    [Fact]
    public void MoveDownAtTheBottomChangesNothing()
    {
        Assert.Null(SampleTree().MoveDown(CarId, Now));
    }

    // Thứ tự có chỗ trống sau khi chuyển hay xoá danh mục; đổi chỗ thì đánh số lại cả nhóm từ 1
    [Fact]
    public void ReorderingRenumbersTheGroupFromOne()
    {
        var first = Saved(1, "A", parentId: null, sortOrder: 4);
        var second = Saved(2, "B", parentId: null, sortOrder: 9);
        var third = Saved(3, "C", parentId: null, sortOrder: 9);
        var tree = new CategoryTree([first, second, third]);

        tree.MoveDown(first.Id, Now);

        Assert.Equal([1, 2, 3], new[] { second, first, third }.Select(category => category.SortOrder));
    }

    // T33: ẩn cha không sửa dòng con
    [Fact]
    public void HidingAParentKeepsChildrenUnchanged()
    {
        var tree = SampleTree(out var byId);

        var isChanged = tree.Hide(CarWashId, Now);

        Assert.True(isChanged);
        Assert.True(byId[CarWashId].IsHidden);
        Assert.False(byId[MotorbikeId].IsHidden);
    }

    [Fact]
    public void HidingTwiceChangesNothingTheSecondTime()
    {
        var tree = SampleTree();
        tree.Hide(OilId, Now);

        Assert.False(tree.Hide(OilId, Now));
    }

    [Fact]
    public void ShowingAVisibleCategoryChangesNothing()
    {
        Assert.False(SampleTree().Show(OilId, Now));
    }

    [Fact]
    public void ShowingAHiddenCategoryMakesItVisible()
    {
        var tree = SampleTree(out var byId);
        tree.Hide(OilId, Now);

        Assert.True(tree.Show(OilId, Now));
        Assert.False(byId[OilId].IsHidden);
    }

    [Fact]
    public void CategoryWithChildrenIsNotDeletable()
    {
        var exception = Assert.Throws<BusinessRuleException>(() => SampleTree().GetDeletable(CarWashId));

        Assert.Equal(CategoryErrors.HasChildrenCode, exception.Code);
    }

    [Fact]
    public void ChildCategoryIsDeletableAsFarAsTheTreeIsConcerned()
    {
        Assert.Equal(MotorbikeId, SampleTree().GetDeletable(MotorbikeId).Id);
    }

    private static List<Category> TreeWith(Category extra)
    {
        SampleTree(out var byId);
        return [.. byId.Values, extra];
    }

    // Id, danh mục cha do cơ sở dữ liệu và CategoryTree đặt; test tạo sẵn danh mục "đã lưu" để kiểm tra quy tắc
    private static Category Saved(long id, string name, long? parentId, int sortOrder)
    {
        var category = Category.CreateTopLevel(name, sortOrder, Now);
        SetProperty(category, nameof(Category.Id), id);
        SetProperty(category, nameof(Category.ParentId), parentId);
        return category;
    }

    private static void SetProperty(Category category, string propertyName, object? value) =>
        typeof(Category).GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)!.SetValue(category, value);
}
