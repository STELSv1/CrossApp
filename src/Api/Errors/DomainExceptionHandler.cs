using Core;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Api.Errors;

// Перетворює винятки Core на HTTP-коди у форматі ProblemDetails (RFC 9457).
// Невідомі винятки отримують 500 без деталей: stack trace клієнту не показується.
internal sealed class DomainExceptionHandler(IProblemDetailsService problemDetails) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        (int status, string title, string? detail) = exception switch
        {
            DomainException ex => (StatusCodes.Status409Conflict, "Порушено бізнес-правило.", ex.Message),
            ArgumentException ex => (StatusCodes.Status400BadRequest, "Некоректний запит.", ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера.", null)
        };

        httpContext.Response.StatusCode = status;

        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail
            }
        });
    }
}
