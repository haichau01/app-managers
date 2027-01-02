namespace AppManagers.Shared.Trash;

/// <summary>Dọn Thùng rác hết hạn: mục lỗi không được chặn các mục sau, nếu không dữ liệu hết hạn nằm lại mãi (mục 4.12).</summary>
public static class TrashCleanup
{
    /// <exception cref="AggregateException">Mọi lỗi gặp phải, ném sau khi đã làm hết các mục.</exception>
    public static async Task RunEachAsync<TItem>(IEnumerable<TItem> items, Func<TItem, Task> purge)
    {
        var errors = new List<Exception>();
        foreach (var item in items)
        {
            try
            {
                await purge(item);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                errors.Add(exception);
            }
        }

        if (errors.Count > 0)
        {
            throw new AggregateException(errors);
        }
    }
}
