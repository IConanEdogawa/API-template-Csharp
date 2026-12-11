using App.Application.Abstractions;
using App.Application.DTOs;
using App.Application.UseCases.Users.Commands;
using Mapster;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace App.Application.UseCases.Users.Handlers
{
    public class LoginUserCommandHandler : IRequestHandler<LoginUserCommand, LoginResult>
    {
        private readonly IAppDbContext _db;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _tokens;

        public LoginUserCommandHandler(IAppDbContext db, IPasswordHasher passwordHasher, IJwtTokenGenerator tokens)
        {
            _db = db;
            _passwordHasher = passwordHasher;
            _tokens = tokens;
        }

        public async Task<LoginResult> Handle(LoginUserCommand request, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrEmpty(request.Password))
                return new LoginResult(false, "UserName and Password are required.", null, null);

            var userName = request.UserName.Trim();
            var user = await _db.Users.FirstOrDefaultAsync(
                candidate => candidate.UserName == userName && !candidate.IsDeleted, cancellationToken);

            if (user is null || !_passwordHasher.Verify(request.Password, user.Password))
                return new LoginResult(false, "Invalid username or password.", null, null);

            var dto = user.Adapt<UserDto>();
            return new LoginResult(true, "Login successful.", _tokens.Create(dto), dto);
        }
    }
}
