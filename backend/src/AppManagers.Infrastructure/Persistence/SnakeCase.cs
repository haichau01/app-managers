using System.Text;

namespace AppManagers.Infrastructure.Persistence;

/// <summary>Đổi tên C# sang dạng của cơ sở dữ liệu: PaymentAttemptId thành payment_attempt_id (mục 7 thiết kế source base).</summary>
public static class SnakeCase
{
    public static string FromPascalCase(string name)
    {
        var result = new StringBuilder(name.Length + 8);
        for (var index = 0; index < name.Length; index++)
        {
            var current = name[index];
            if (index > 0 && char.IsUpper(current) && StartsNewWord(name, index))
            {
                result.Append('_');
            }

            result.Append(char.ToLowerInvariant(current));
        }

        return result.ToString();
    }

    // "OrderId" tách trước I; "HTMLParser" tách trước P (chữ hoa đứng trước chữ thường)
    private static bool StartsNewWord(string name, int index)
    {
        var previous = name[index - 1];
        if (char.IsLower(previous) || char.IsDigit(previous))
        {
            return true;
        }

        var hasNext = index + 1 < name.Length;
        return char.IsUpper(previous) && hasNext && char.IsLower(name[index + 1]);
    }
}
