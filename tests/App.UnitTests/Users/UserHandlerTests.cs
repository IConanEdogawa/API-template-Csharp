using App.Application.Abstractions;
using App.Application.Common;
using App.Application.DTOs;
using App.Application.UseCases.Users.Commands;
using App.Application.UseCases.Users.Handlers;
using App.Application.UseCases.Users.Queries;
using App.Domain.Entities.Models;
#if (rabbitmq)
using App.Domain.Events;
#endif
using App.UnitTests.Support;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using NSubstitute;
using Shouldly;

namespace App.UnitTests.Users
{
    public class RegisterUserCommandHandlerTests
    {
        [Fact]
        public async Task Stores_a_hash_clears_the_cache_and_publishes()
        {
            using var db = new TestDb();
            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Hash("secret1").Returns("hashed-secret");
            var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
            await cache.SetAsync(CacheKeys.AllUsers, new byte[] { 1, 2, 3 });
#if (rabbitmq)
            var publisher = Substitute.For<IUserRegisteredPublisher>();
            publisher.PublishAsync(Arg.Any<UserRegistered>(), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);
            var handler = new RegisterUserCommandHandler(db.Context, hasher, cache, publisher);
#else
            var handler = new RegisterUserCommandHandler(db.Context, hasher, cache);
#endif

            var result = await handler.Handle(new RegisterUserCommand
            {
                FullName = "Ada Lovelace",
                UserName = " ada ",
                Age = 30,
                Email = "Ada@Example.com",
                Password = "secret1"
            }, CancellationToken.None);

            result.IsSuccess.ShouldBeTrue();
            result.StatusCode.ShouldBe(201);
            var saved = db.Context.Users.Single();
            saved.UserName.ShouldBe("ada");
            saved.Email.ShouldBe("ada@example.com");
            saved.Password.ShouldBe("hashed-secret");
            (await cache.GetAsync(CacheKeys.AllUsers)).ShouldBeNull();
#if (rabbitmq)
            await publisher.Received(1).PublishAsync(
                Arg.Is<UserRegistered>(evt => evt.UserId == saved.Id && evt.UserName == "ada" && evt.Email == "ada@example.com"),
                Arg.Any<CancellationToken>());
#endif
        }

        [Fact]
        public async Task Rejects_a_duplicate_username_without_publishing()
        {
            using var db = new TestDb();
            db.Context.Users.Add(new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Existing",
                UserName = "ada",
                Age = 20,
                Email = "ada@example.com",
                Password = "hashed"
            });
            await db.Context.SaveChangesAsync();
            var hasher = Substitute.For<IPasswordHasher>();
            var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
#if (rabbitmq)
            var publisher = Substitute.For<IUserRegisteredPublisher>();
            var handler = new RegisterUserCommandHandler(db.Context, hasher, cache, publisher);
#else
            var handler = new RegisterUserCommandHandler(db.Context, hasher, cache);
#endif

            var act = () => handler.Handle(new RegisterUserCommand
            {
                FullName = "Other",
                UserName = "ada",
                Age = 21,
                Email = "other@example.com",
                Password = "secret1"
            }, CancellationToken.None);

            await act.ShouldThrowAsync<ConflictException>();
            hasher.DidNotReceive().Hash(Arg.Any<string>());
#if (rabbitmq)
            await publisher.DidNotReceive().PublishAsync(Arg.Any<UserRegistered>(), Arg.Any<CancellationToken>());
#endif
        }
    }

    public class LoginUserCommandHandlerTests
    {
        [Fact]
        public async Task Returns_a_token_for_a_matching_password()
        {
            using var db = new TestDb();
            var user = new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Ada Lovelace",
                UserName = "ada",
                Age = 30,
                Email = "ada@example.com",
                Password = "hashed-secret",
                CreatedDate = DateTimeOffset.UtcNow
            };
            db.Context.Users.Add(user);
            await db.Context.SaveChangesAsync();

            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Verify("secret1", "hashed-secret").Returns(true);
            var tokens = Substitute.For<IJwtTokenGenerator>();
            tokens.Create(Arg.Any<UserDto>()).Returns("header.payload.sig");
            var handler = new LoginUserCommandHandler(db.Context, hasher, tokens);

            var result = await handler.Handle(new LoginUserCommand { UserName = "ada", Password = "secret1" }, CancellationToken.None);

            result.IsSuccess.ShouldBeTrue();
            result.AccessToken.ShouldBe("header.payload.sig");
            result.User.ShouldNotBeNull();
            result.User!.UserName.ShouldBe("ada");
            result.User.Email.ShouldBe("ada@example.com");
        }

        [Fact]
        public async Task Rejects_an_unknown_user()
        {
            using var db = new TestDb();
            var hasher = Substitute.For<IPasswordHasher>();
            var tokens = Substitute.For<IJwtTokenGenerator>();
            var handler = new LoginUserCommandHandler(db.Context, hasher, tokens);

            var result = await handler.Handle(new LoginUserCommand { UserName = "missing", Password = "secret1" }, CancellationToken.None);

            result.IsSuccess.ShouldBeFalse();
            result.AccessToken.ShouldBeNull();
            hasher.DidNotReceive().Verify(Arg.Any<string>(), Arg.Any<string>());
            tokens.DidNotReceive().Create(Arg.Any<UserDto>());
        }

        [Fact]
        public async Task Rejects_a_bad_password()
        {
            using var db = new TestDb();
            db.Context.Users.Add(new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Ada",
                UserName = "ada",
                Age = 30,
                Email = "ada@example.com",
                Password = "hashed-secret"
            });
            await db.Context.SaveChangesAsync();
            var hasher = Substitute.For<IPasswordHasher>();
            hasher.Verify("wrong", "hashed-secret").Returns(false);
            var tokens = Substitute.For<IJwtTokenGenerator>();
            var handler = new LoginUserCommandHandler(db.Context, hasher, tokens);

            var result = await handler.Handle(new LoginUserCommand { UserName = "ada", Password = "wrong" }, CancellationToken.None);

            result.IsSuccess.ShouldBeFalse();
            tokens.DidNotReceive().Create(Arg.Any<UserDto>());
        }
    }

    public class GetAllUsersQueryHandlerTests
    {
        [Fact]
        public async Task Returns_mapped_users_and_serves_the_second_call_from_cache()
        {
            using var db = new TestDb();
            db.Context.Users.Add(new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Ada Lovelace",
                UserName = "ada",
                Age = 30,
                Email = "ada@example.com",
                Password = "hashed-secret",
                CreatedDate = DateTimeOffset.UtcNow
            });
            await db.Context.SaveChangesAsync();
            var cache = new MemoryDistributedCache(Options.Create(new MemoryDistributedCacheOptions()));
            var handler = new GetAllUsersQueryHandler(db.Context, cache);

            var first = await handler.Handle(new GetAllUsersQuery(), CancellationToken.None);
            db.Context.Users.Add(new UserModel
            {
                Id = Guid.NewGuid(),
                FullName = "Grace Hopper",
                UserName = "grace",
                Age = 40,
                Email = "grace@example.com",
                Password = "other-hash",
                CreatedDate = DateTimeOffset.UtcNow
            });
            await db.Context.SaveChangesAsync();
            var second = await handler.Handle(new GetAllUsersQuery(), CancellationToken.None);

            first.Count.ShouldBe(1);
            first[0].UserName.ShouldBe("ada");
            first[0].Email.ShouldBe("ada@example.com");
            second.Count.ShouldBe(1);
            second[0].UserName.ShouldBe("ada");
        }
    }
}
