#if (rabbitmq)
namespace App.Domain.Events
{
    public class UserRegistered
    {
        public Guid UserId { get; init; }
        public string UserName { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public DateTimeOffset RegisteredAt { get; init; }
    }
}
#endif
