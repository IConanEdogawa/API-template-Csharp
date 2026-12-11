using App.Application.Abstractions;
using App.Application.Common;
using App.Application.UseCases.Users.Commands;
using App.Domain.Entities.Models;
#if (rabbitmq)
using App.Domain.Events;
#endif
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace App.Application.UseCases.Users.Handlers
{
    public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, ResponseModel>
    {
        private readonly IAppDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IDistributedCache _cache;
#if (rabbitmq)
        private readonly IUserRegisteredPublisher _publisher;
#endif

        public RegisterUserCommandHandler(
            IAppDbContext db,
            IPasswordHasher passwordHasher,
            IDistributedCache cache
#if (rabbitmq)
            , IUserRegisteredPublisher publisher
#endif
            )
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _cache = cache;
#if (rabbitmq)
            _publisher = publisher;
#endif
        }

        public async Task<ResponseModel> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            var userName = request.UserName.Trim();
            var email = request.Email.Trim().ToLowerInvariant();

            var exists = await _db.Users.AnyAsync(
                user => user.UserName == userName || user.Email == email, cancellationToken);
            if (exists)
                throw new ConflictException("User with this username or email already exists.");

            var createdAt = DateTimeOffset.UtcNow;
            var user = new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = request.FullName.Trim(),
                UserName = userName,
                Age = request.Age,
                Email = email,
                Password = _passwordHasher.Hash(request.Password),
                CreatedDate = createdAt,
                UpdatedDate = createdAt
            };

            await _db.Users.AddAsync(user, cancellationToken);
#if (rabbitmq)
            await _publisher.PublishAsync(new UserRegistered
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                RegisteredAt = user.CreatedDate
            }, cancellationToken);
#endif
            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueViolation(exception))
            {
                throw new ConflictException("User with this username or email already exists.");
            }

            await _cache.RemoveAsync(CacheKeys.AllUsers, cancellationToken);
            return new ResponseModel { Message = "User registered.", StatusCode = 201, IsSuccess = true };
        }

        private static bool IsUniqueViolation(DbUpdateException exception)
        {
            var inner = exception.InnerException;
            if (inner is null)
                return false;

            var sqlState = inner.GetType().GetProperty("SqlState")?.GetValue(inner) as string;
            return sqlState == "23505";
        }
    }
}
