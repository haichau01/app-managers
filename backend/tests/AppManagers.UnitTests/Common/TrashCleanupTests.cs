using AppManagers.Shared.Trash;

namespace AppManagers.UnitTests.Common;

public sealed class TrashCleanupTests
{
    [Fact]
    public async Task OneFailingItemDoesNotStopTheOthers()
    {
        var purged = new List<int>();

        var error = await Assert.ThrowsAsync<AggregateException>(() => TrashCleanup.RunEachAsync([1, 2, 3], item =>
        {
            if (item == 1)
            {
                throw new InvalidOperationException("Mục 1 lỗi");
            }

            purged.Add(item);
            return Task.CompletedTask;
        }));

        Assert.Equal([2, 3], purged);
        Assert.Single(error.InnerExceptions);
    }
}
