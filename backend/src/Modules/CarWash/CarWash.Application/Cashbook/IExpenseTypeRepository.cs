using CarWash.Domain.Cashbook;

namespace CarWash.Application.Cashbook;

public interface IExpenseTypeRepository
{
    /// <summary>Nạp để sửa; trống nếu không có. Gọi sau khi khoá cài đặt quỹ.</summary>
    Task<ExpenseType?> FindForChangeAsync(long expenseTypeId, CancellationToken cancellationToken);

    void Add(ExpenseType expenseType);
}
