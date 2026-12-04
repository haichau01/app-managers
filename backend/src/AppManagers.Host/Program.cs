using AppManagers.Host.Errors;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseApiProblemDetails();

app.MapHealthChecks("/api/health").WithMetadata(new HttpMethodMetadata([HttpMethods.Get]));

app.Run();
