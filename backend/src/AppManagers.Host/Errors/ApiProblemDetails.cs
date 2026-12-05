namespace AppManagers.Host.Errors;

/// <summary>
/// Mọi lỗi API trả ProblemDetails có trường "code" ổn định (mục 6 thiết kế source base).
/// Gồm lỗi kiểm tra dữ liệu, đường dẫn không có, lỗi máy chủ.
/// </summary>
internal static class ApiProblemDetails
{
    public const string CodeExtensionName = "code";

    private static readonly Dictionary<int, string> CodeByStatus = new()
    {
        [StatusCodes.Status400BadRequest] = ErrorCodes.BadRequest,
        [StatusCodes.Status401Unauthorized] = ErrorCodes.Unauthenticated,
        [StatusCodes.Status403Forbidden] = ErrorCodes.Forbidden,
        [StatusCodes.Status404NotFound] = ErrorCodes.NotFound,
        [StatusCodes.Status405MethodNotAllowed] = ErrorCodes.MethodNotAllowed,
        [StatusCodes.Status429TooManyRequests] = ErrorCodes.TooManyAttempts,
        [StatusCodes.Status500InternalServerError] = ErrorCodes.InternalError,
    };

    public static IServiceCollection AddApiProblemDetails(this IServiceCollection services) =>
        services
            .AddProblemDetails(options => options.CustomizeProblemDetails = AddErrorCode)
            .AddExceptionHandler<BusinessRuleExceptionHandler>();

    /// <summary>
    /// Lỗi chưa bắt và lỗi không có nội dung (như 404) đều trả ProblemDetails, không lộ chi tiết lỗi.
    /// </summary>
    public static WebApplication UseApiProblemDetails(this WebApplication app)
    {
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            // Lúc lập trình, Minimal API ném lỗi này khi JSON hỏng; giữ mã 400 như lúc chạy thật
            StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode
                : StatusCodes.Status500InternalServerError,
        });
        app.UseStatusCodePages();
        return app;
    }

    private static void AddErrorCode(ProblemDetailsContext context)
    {
        var extensions = context.ProblemDetails.Extensions;

        // Lỗi nghiệp vụ đã đặt mã riêng thì giữ nguyên
        if (extensions.ContainsKey(CodeExtensionName))
        {
            return;
        }

        extensions[CodeExtensionName] = ChooseCode(context);
    }

    private static string ChooseCode(ProblemDetailsContext context)
    {
        if (context.ProblemDetails is HttpValidationProblemDetails)
        {
            return ErrorCodes.ValidationFailed;
        }

        var status = context.ProblemDetails.Status ?? context.HttpContext.Response.StatusCode;
        return CodeByStatus.GetValueOrDefault(status, ErrorCodes.OtherHttpError);
    }
}
