using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using QuickBite.Domain.Common;

namespace QuickBite.Api.ErrorHandling;

/// <summary>
/// The one place that turns exceptions into HTTP. Controllers never need try/catch.
/// Expected refusals become 404, 409 or 422. Anything else is a bug: log it all, tell the caller nothing.
/// </summary>
public sealed class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest; // the caller hung up
            return true;
        }

        var problem = exception switch
        {
            NotFoundException e => Problem(StatusCodes.Status404NotFound, "Not found", e.Message),
            ConflictException e => Problem(StatusCodes.Status409Conflict, "Conflict", e.Message),
            BusinessRuleException e => Problem(StatusCodes.Status422UnprocessableEntity, "Business rule violated", e.Message),
            _ => Problem(StatusCodes.Status500InternalServerError, "Something went wrong",
                "An unexpected error occurred. Quote the traceId when you report it.")
        };

        if (exception is BusinessRuleException { Problems.Count: > 0 } rule)
            problem.Extensions["problems"] = rule.Problems;

        if (exception is not DomainException)
            logger.LogError(exception, "Unexpected error on {Method} {Path}", context.Request.Method, context.Request.Path);

        context.Response.StatusCode = problem.Status!.Value;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }

    private static ProblemDetails Problem(int status, string title, string detail) =>
        new() { Status = status, Title = title, Detail = detail };
}
