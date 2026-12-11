using App.Application.DTOs;
using MediatR;

namespace App.Application.UseCases.Users.Commands
{
    public record LoginResult(bool IsSuccess, string Message, string? AccessToken, UserDto? User);

    public class LoginUserCommand : IRequest<LoginResult>
    {
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
