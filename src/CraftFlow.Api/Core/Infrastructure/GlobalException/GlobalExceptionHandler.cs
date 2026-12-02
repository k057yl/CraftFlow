using CraftFlow.SharedKernel.Constants;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CraftFlow.Api.Core.Infrastructure.GlobalException;

public class GlobalExceptionHandler : IExceptionHandler
{
    private const string PROBLEM_TYPE_500 = "https://tools.ietf.org/html/rfc7231#section-6.6.1";
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);

        var details = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = ErrorCodes.General.INTERNAL_SERVER_ERROR,
            Type = PROBLEM_TYPE_500,
            Detail = _environment.IsDevelopment()
                ? exception.Message
                : ErrorCodes.General.INTERNAL_SERVER_ERROR
        };

        httpContext.Response.StatusCode = details.Status.Value;
        await httpContext.Response.WriteAsJsonAsync(details, cancellationToken);

        return true;
    }
}