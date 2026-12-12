namespace AppManagers.Shared.Abstractions;

/// <summary>
/// Cấp mã người dùng thấy (HD000001, PT000001...) từ bảng counters, trong cùng transaction với bản ghi dùng mã (mục 16.2).
/// Transaction bị huỷ thì bộ đếm cũng không tăng, nên dãy mã hoá đơn không bị khuyết.
/// </summary>
public interface ICodeGenerator
{
    /// <summary>
    /// Cấp mọi mã của một transaction trong <b>một lần gọi</b>, để luôn khoá bộ đếm theo cùng một thứ tự (mục 5 thiết kế source base, bậc 8).
    /// Phải gọi trong <see cref="IUnitOfWork.RunInTransactionAsync{TResult}"/>.
    /// </summary>
    /// <param name="prefixes">Loại mã cần cấp, lặp lại nếu cần nhiều mã cùng loại, ví dụ ["HD", "PT", "PT"].</param>
    /// <returns>Mã theo đúng thứ tự của <paramref name="prefixes"/>.</returns>
    Task<IReadOnlyList<string>> IssueAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken);

    /// <summary>
    /// Tạo bộ đếm còn thiếu, bắt đầu từ 0, cho loại mã chỉ biết lúc chạy như <c>KA-PT</c> của một khu trọ. Loại mã cố định thì
    /// migration đã tạo, và <see cref="IssueAsync"/> báo lỗi khi gặp loại lạ.
    /// </summary>
    Task RegisterAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken);

    /// <summary>Đưa bộ đếm về đầu, mã cấp tiếp theo là số 1. Chỉ dùng khi xoá dữ liệu thử (mục 4.7 bước 5).</summary>
    Task ResetAsync(IReadOnlyList<string> prefixes, CancellationToken cancellationToken);
}
