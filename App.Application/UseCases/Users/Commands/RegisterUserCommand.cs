using App.Domain.Entities.Models;
using MediatR;

namespace App.Application.UseCases.Users.Commands
{
    public class RegisterUserCommand : IRequest<ResponseModel>
    {
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public int Age { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
