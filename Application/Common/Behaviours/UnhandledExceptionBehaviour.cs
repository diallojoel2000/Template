using Application.Common.Exceptions;
using Application.Common.Security;
using Microsoft.Extensions.Logging;

namespace Application.Common.Behaviours;

public class UnhandledExceptionBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly ILogger<TRequest> _logger;

    public UnhandledExceptionBehaviour(ILogger<TRequest> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (Exception ex) when (!IsExpected(ex, cancellationToken))
        {
            var requestName = typeof(TRequest).Name;

            _logger.LogError(ex, "Template Request: Unhandled Exception for Request {Name} {@Request}", requestName, SensitiveRequestAttribute.Redact(request));

            throw;
        }
    }

    // Client errors and cancellations are handled by the API layer and aren't server faults.
    private static bool IsExpected(Exception ex, CancellationToken cancellationToken) =>
        ex is ValidationException or NotFoundException or ForbiddenAccessException or UnauthorizedAccessException
        || (ex is OperationCanceledException && cancellationToken.IsCancellationRequested);
}
