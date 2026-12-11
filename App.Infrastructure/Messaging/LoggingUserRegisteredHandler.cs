#if (rabbitmq)
using App.Domain.Events;
using Microsoft.Extensions.Logging;

namespace App.Infrastructure.Messaging
{
    public sealed class LoggingUserRegisteredHandler : IUserRegisteredHandler
    {
        private readonly ILogger<LoggingUserRegisteredHandler> _logger;

        public LoggingUserRegisteredHandler(ILogger<LoggingUserRegisteredHandler> logger)
        {
            _logger = logger;
        }

        public Task HandleAsync(UserRegistered message, CancellationToken cancellationToken)
        {
            _logger.LogInformation(
                "User {UserId} ({UserName}) registered at {RegisteredAt}",
                message.UserId,
                message.UserName,
                message.RegisteredAt);
            return Task.CompletedTask;
        }
    }
}
#endif
