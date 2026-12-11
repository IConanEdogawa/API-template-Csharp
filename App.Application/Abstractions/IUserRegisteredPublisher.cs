#if (rabbitmq)
using App.Domain.Events;

namespace App.Application.Abstractions
{
    public interface IUserRegisteredPublisher
    {
        Task PublishAsync(UserRegistered user, CancellationToken cancellationToken);
    }
}
#endif
