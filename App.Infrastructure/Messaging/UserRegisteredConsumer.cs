#if (rabbitmq)
using App.Domain.Events;
using MassTransit;

namespace App.Infrastructure.Messaging
{
    public sealed class UserRegisteredConsumer : IConsumer<UserRegistered>
    {
        private readonly IUserRegisteredHandler _handler;

        public UserRegisteredConsumer(IUserRegisteredHandler handler)
        {
            _handler = handler;
        }

        public Task Consume(ConsumeContext<UserRegistered> context) =>
            _handler.HandleAsync(context.Message, context.CancellationToken);
    }
}
#endif
