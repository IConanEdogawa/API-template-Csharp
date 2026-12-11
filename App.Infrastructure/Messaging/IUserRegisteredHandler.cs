#if (rabbitmq)
using App.Domain.Events;

namespace App.Infrastructure.Messaging
{
    public interface IUserRegisteredHandler
    {
        Task HandleAsync(UserRegistered message, CancellationToken cancellationToken);
    }
}
#endif
