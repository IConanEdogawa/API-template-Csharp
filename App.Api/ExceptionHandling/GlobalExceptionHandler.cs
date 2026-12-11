using App.Application.Common;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;

namespace App.Api.ExceptionHandling
{
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (status, title, detail, errors) = exception switch
            {
                ValidationException validation => (
                    StatusCodes.Status400BadRequest,
                    "Validation failed",
                    "One or more validation errors occurred.",
                    (object?)validation.Errors
                        .GroupBy(error => error.PropertyName)
                        .ToDictionary(group => group.Key, group => group.Select(error => error.ErrorMessage).ToArray())),
                ConflictException conflict => (
                    StatusCodes.Status409Conflict,
                    "Conflict",
                    conflict.Message,
                    null),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    "An unexpected error occurred.",
                    "An unexpected error occurred.",
                    null)
            };

            if (status == StatusCodes.Status500InternalServerError)
                _logger.LogError(exception, "Unhandled exception");

            var extensions = new Dictionary<string, object?>();
            if (errors is not null)
                extensions["errors"] = errors;

            await Results.Problem(
                title: title,
                detail: detail,
                statusCode: status,
                instance: httpContext.Request.Path,
                extensions: extensions.Count == 0 ? null : extensions).ExecuteAsync(httpContext);

            return true;
        }
    }
}
