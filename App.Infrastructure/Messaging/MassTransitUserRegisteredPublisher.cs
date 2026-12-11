#if (rabbitmq)
using App.Application.Abstractions;
using App.Domain.Events;
using MassTransit;

namespace App.Infrastructure.Messaging
{
    public sealed class MassTransitUserRegisteredPublisher : IUserRegisteredPublisher
    {
        private readonly IPublishEndpoint _publishEndpoint;

        public MassTransitUserRegisteredPublisher(IPublishEndpoint publishEndpoint)
        {
            _publishEndpoint = publishEndpoint;
        }

        public Task PublishAsync(UserRegistered user, CancellationToken cancellationToken) =>
            _publishEndpoint.Publish(user, cancellationToken);
    }
}
#endif
