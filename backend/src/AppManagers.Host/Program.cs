using AppManagers.Host.Errors;
using AppManagers.Host.Frontend;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddFrontendHosting();

var app = builder.Build();

app.UseApiProblemDetails();
app.UseFrontendFiles();

app.MapHealthChecks("/api/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get]));

app.MapFrontendFallback();

app.Run();
