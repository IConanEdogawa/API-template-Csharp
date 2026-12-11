using App.Application.Abstractions;
using App.Application.Common;
using App.Application.UseCases.Users.Commands;
using App.Domain.Entities.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace App.Application.UseCases.Users.Handlers
{
    public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, ResponseModel>
    {
        private readonly IAppDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IMemoryCache _cache;

        public RegisterUserCommandHandler(IAppDbContext db, IPasswordHasher passwordHasher, IMemoryCache cache)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _cache = cache;
        }

        public async Task<ResponseModel> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
        {
            var errors = Validate(request);
            if (errors.Count > 0)
                return Fail(400, string.Join(" ", errors));

            var userName = request.UserName.Trim();
            var email = request.Email.Trim().ToLowerInvariant();

            var exists = await _db.Users.AnyAsync(
                u => u.UserName == userName || u.Email == email, cancellationToken);
            if (exists)
                return Fail(409, "User with this username or email already exists.");

            var user = new UserModel
            {
                FullName = request.FullName.Trim(),
                UserName = userName,
                Age = request.Age,
                Email = email,
                Password = _passwordHasher.Hash(request.Password)
            };

            await _db.Users.AddAsync(user, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            _cache.Remove(CacheKeys.AllUsers);

            return new ResponseModel { Message = "User registered.", StatusCode = 201, IsSuccess = true };
        }

        private static List<string> Validate(RegisterUserCommand r)
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(r.FullName)) errors.Add("FullName is required.");
            if (string.IsNullOrWhiteSpace(r.UserName) || r.UserName.Trim().Length < 3) errors.Add("UserName must be at least 3 characters.");
            if (string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@') || r.Email.Trim().Length < 5) errors.Add("Email is invalid.");
            if (r.Age is < 1 or > 120) errors.Add("Age must be between 1 and 120.");
            if (string.IsNullOrEmpty(r.Password) || r.Password.Length < 6) errors.Add("Password must be at least 6 characters.");
            return errors;
        }

        private static ResponseModel Fail(int status, string message) =>
            new() { Message = message, StatusCode = status, IsSuccess = false };
    }
}
