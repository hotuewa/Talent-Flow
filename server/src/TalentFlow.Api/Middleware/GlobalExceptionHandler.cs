using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using TalentFlow.Application.Common.Exceptions;
using ValidationException = TalentFlow.Application.Common.Exceptions.ValidationException;

namespace TalentFlow.Api.Middleware;

/// <summary>
/// Globalny handler wyjątków → RFC 9457 ProblemDetails. Wyjątki domenowe mapowane na 4xx
/// z bezpiecznym komunikatem; nieoczekiwane → 500 generyczne (bez wycieku stacktrace do klienta).
/// Rozszerzymy w Stage 7.7 (redakcja, korelacja).
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        int status;
        ProblemDetails problemDetails;

        switch (exception)
        {
            case ValidationException validation:
                status = StatusCodes.Status400BadRequest;
                problemDetails = new ValidationProblemDetails(validation.Errors) { Status = status };
                break;

            case UnauthorizedException:
                status = StatusCodes.Status401Unauthorized;
                problemDetails = new ProblemDetails { Status = status, Title = "Unauthorized", Detail = exception.Message };
                break;

            case ForbiddenException:
                status = StatusCodes.Status403Forbidden;
                problemDetails = new ProblemDetails { Status = status, Title = "Forbidden", Detail = exception.Message };
                break;

            case ConflictException:
                status = StatusCodes.Status409Conflict;
                problemDetails = new ProblemDetails { Status = status, Title = "Conflict", Detail = exception.Message };
                break;

            case ServiceUnavailableException:
                status = StatusCodes.Status503ServiceUnavailable;
                problemDetails = new ProblemDetails { Status = status, Title = "Service Unavailable", Detail = exception.Message };
                break;

            case NotFoundException:
                status = StatusCodes.Status404NotFound;
                problemDetails = new ProblemDetails { Status = status, Title = "Not Found", Detail = exception.Message };
                break;

            default:
                status = StatusCodes.Status500InternalServerError;
                // Bez Detail — nie wyciekamy szczegółów do klienta (Rule 3).
                problemDetails = new ProblemDetails { Status = status, Title = "An unexpected error occurred" };
                break;
        }

        if (status == StatusCodes.Status500InternalServerError)
            _logger.LogError(exception, "Nieobsłużony wyjątek");
        else
            _logger.LogWarning("Wyjątek obsłużony ({Status}): {Message}", status, exception.Message);

        httpContext.Response.StatusCode = status;

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problemDetails
        });
    }
}
