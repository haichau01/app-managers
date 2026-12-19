using System.Text;

namespace AppManagers.Host.Commands;

/// <summary>Hỏi admin trên màn hình khi chạy lệnh. Mật khẩu gõ không hiện chữ, không nằm trong tham số hay file (người dùng chọn 05/12/2026).</summary>
internal static class ConsolePrompt
{
    /// <summary>Gõ và hiện được tiếng Việt cả trên Windows.</summary>
    public static void UseUtf8()
    {
        Console.InputEncoding = Encoding.UTF8;
        Console.OutputEncoding = Encoding.UTF8;
    }

    public static string Ask(string prompt)
    {
        Console.Write(prompt);
        return Console.ReadLine() ?? string.Empty;
    }

    /// <summary>Hỏi mật khẩu hai lần; khác nhau thì trả null.</summary>
    public static string? AskNewPassword(string prompt)
    {
        var password = AskPassword(prompt);
        return password == AskPassword("Nhập lại mật khẩu: ") ? password : null;
    }

    public static string AskPassword(string prompt)
    {
        Console.Write(prompt);

        // Nhập từ file hoặc ống dẫn thì không có bàn phím để ẩn chữ.
        // Chạy nhầm docker compose run -T trên terminal cũng rơi vào đây, và terminal sẽ hiện mật khẩu
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine("(Không ẩn được chữ: mật khẩu có thể hiện trên màn hình. Chạy lệnh không có -T để ẩn.)");
            return Console.ReadLine() ?? string.Empty;
        }

        var password = new StringBuilder();
        for (var key = Console.ReadKey(intercept: true); key.Key != ConsoleKey.Enter; key = Console.ReadKey(intercept: true))
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                password.Length = Math.Max(0, password.Length - 1);
                continue;
            }

            // Bỏ ký tự điều khiển (mũi tên, F1, Esc, Tab): mật khẩu có ký tự này thì không gõ được trên điện thoại khi đăng nhập
            if (char.IsControl(key.KeyChar))
            {
                continue;
            }

            password.Append(key.KeyChar);
        }

        Console.WriteLine();
        return password.ToString();
    }
}
