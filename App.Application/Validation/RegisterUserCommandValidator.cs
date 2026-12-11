using App.Application.UseCases.Users.Commands;
using FluentValidation;

namespace App.Application.Validation
{
    public sealed class RegisterUserCommandValidator : AbstractValidator<RegisterUserCommand>
    {
        public RegisterUserCommandValidator()
        {
            RuleFor(command => command.FullName).NotEmpty().MaximumLength(200);
            RuleFor(command => command.UserName).NotEmpty().MinimumLength(3).MaximumLength(64);
            RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
            RuleFor(command => command.Age).InclusiveBetween(1, 120);
            RuleFor(command => command.Password).NotEmpty().MinimumLength(6).MaximumLength(72);
        }
    }
}
