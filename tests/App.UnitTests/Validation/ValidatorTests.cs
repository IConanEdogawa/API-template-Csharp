using App.Application.Common;
using App.Application.UseCases.Users.Commands;
using App.Application.Validation;
using FluentValidation;
using FluentValidation.TestHelper;
using MediatR;
using Shouldly;

namespace App.UnitTests.Validation
{
    public class RegisterUserCommandValidatorTests
    {
        private readonly RegisterUserCommandValidator _validator = new();

        [Fact]
        public void Accepts_a_valid_command()
        {
            var result = _validator.TestValidate(Valid());
            result.IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_an_empty_name()
        {
            var command = Valid();
            command.FullName = " ";
            _validator.TestValidate(command).ShouldHaveValidationErrorFor(item => item.FullName);
        }

        [Fact]
        public void Rejects_a_short_username()
        {
            var command = Valid();
            command.UserName = "ab";
            _validator.TestValidate(command).ShouldHaveValidationErrorFor(item => item.UserName);
        }

        [Fact]
        public void Rejects_a_bad_email()
        {
            var command = Valid();
            command.Email = "not-an-email";
            _validator.TestValidate(command).ShouldHaveValidationErrorFor(item => item.Email);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(121)]
        public void Rejects_an_age_outside_1_to_120(int age)
        {
            var command = Valid();
            command.Age = age;
            _validator.TestValidate(command).ShouldHaveValidationErrorFor(item => item.Age);
        }

        [Fact]
        public void Rejects_a_short_password()
        {
            var command = Valid();
            command.Password = "12345";
            _validator.TestValidate(command).ShouldHaveValidationErrorFor(item => item.Password);
        }

        private static RegisterUserCommand Valid() => new()
        {
            FullName = "Ada Lovelace",
            UserName = "ada",
            Age = 30,
            Email = "ada@example.com",
            Password = "secret1"
        };
    }

    public class LoginUserCommandValidatorTests
    {
        private readonly LoginUserCommandValidator _validator = new();

        [Fact]
        public void Accepts_username_and_password()
        {
            var result = _validator.TestValidate(new LoginUserCommand { UserName = "ada", Password = "secret1" });
            result.IsValid.ShouldBeTrue();
        }

        [Fact]
        public void Rejects_missing_fields()
        {
            var result = _validator.TestValidate(new LoginUserCommand());
            result.ShouldHaveValidationErrorFor(item => item.UserName);
            result.ShouldHaveValidationErrorFor(item => item.Password);
        }
    }

    public class ValidationBehaviorTests
    {
        [Fact]
        public async Task Throws_when_a_validator_fails()
        {
            var behavior = new ValidationBehavior<NameRequest, string>(new IValidator<NameRequest>[] { new NameValidator() });
            var act = () => behavior.Handle(new NameRequest(), _ => Task.FromResult("ok"), CancellationToken.None);
            await act.ShouldThrowAsync<ValidationException>();
        }

        [Fact]
        public async Task Calls_next_when_the_request_is_valid()
        {
            var behavior = new ValidationBehavior<NameRequest, string>(new IValidator<NameRequest>[] { new NameValidator() });
            var result = await behavior.Handle(
                new NameRequest { Name = "ada" },
                _ => Task.FromResult("ok"),
                CancellationToken.None);
            result.ShouldBe("ok");
        }

        private sealed class NameRequest : IRequest<string>
        {
            public string Name { get; set; } = string.Empty;
        }

        private sealed class NameValidator : AbstractValidator<NameRequest>
        {
            public NameValidator()
            {
                RuleFor(request => request.Name).NotEmpty();
            }
        }
    }
}
