using App.Application.UseCases.Users.Commands;
using FluentValidation;

namespace App.Application.Validation
{
    public sealed class LoginUserCommandValidator : AbstractValidator<LoginUserCommand>
    {
        public LoginUserCommandValidator()
        {
            RuleFor(command => command.UserName).NotEmpty().MaximumLength(64);
            RuleFor(command => command.Password).NotEmpty().MaximumLength(72);
        }
    }
}
