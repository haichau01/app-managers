using CarWash.Domain.Cashbook;
using CarWash.Domain.Common;

namespace CarWash.Application.Cashbook;

public interface IFundRepository
{
    /// <summary>Mọi quỹ của mảng, có theo dõi để sửa. Gọi sau khi đã khoá cài đặt quỹ.</summary>
    Task<IReadOnlyList<Fund>> ListForChangeAsync(BusinessLine businessLine, CancellationToken cancellationToken);

    void Add(Fund fund);
}
