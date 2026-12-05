using AppManagers.Shared.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AppManagers.Host.Errors;

/// <summary>
/// Đổi lỗi nghiệp vụ thành ProblemDetails ở một chỗ (mục 6 thiết kế source base): <see cref="BusinessRuleKind"/> ra mã HTTP,
/// <see cref="BusinessRuleException.Code"/> ra "code", dữ liệu kèm ra trường riêng.
/// Câu báo lỗi viết sẵn cho người dùng, không có thông tin khách, nên gửi được nguyên văn.
/// </summary>
internal sealed class BusinessRuleExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    private static readonly Dictionary<BusinessRuleKind, int> StatusByKind = new()
    {
        [BusinessRuleKind.Invalid] = StatusCodes.Status400BadRequest,
        [BusinessRuleKind.Forbidden] = StatusCodes.Status403Forbidden,
        [BusinessRuleKind.NotFound] = StatusCodes.Status404NotFound,
        [BusinessRuleKind.Conflict] = StatusCodes.Status409Conflict,
    };

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not BusinessRuleException businessRule)
        {
            return false;
        }

        var status = StatusByKind[businessRule.Kind];
        httpContext.Response.StatusCode = status;

        var problem = new ProblemDetails { Status = status, Detail = businessRule.Message };
        problem.Extensions[ApiProblemDetails.CodeExtensionName] = businessRule.Code;
        foreach (var (name, value) in businessRule.Details)
        {
            problem.Extensions[name] = value;
        }

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
