using Application.Users;
using FluentAssertions;

namespace Application.UnitTest.Users.Commands.Create
{
    public class CreateUserValidatorTests
    {
        private readonly CreateUserValidator _validator;

        public CreateUserValidatorTests()
        {
            _validator = new CreateUserValidator();
        }

        [Fact]
        public void ValidCommand_ShouldNotHaveAnyErrors()
        {
            var command = new CreateUserCommand
            {
                FullName = "John Doe",
                UserName = "johndoe",
                Email = "john@example.com",
                Password = "Password123!"
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void EmptyFullName_ShouldHaveValidationError(string? fullName)
        {
            var command = new CreateUserCommand
            {
                FullName = fullName!,
                UserName = "johndoe",
                Email = "john@example.com",
                Password = "Password123!"
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "FullName");
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-an-email")]
        public void InvalidEmail_ShouldHaveValidationError(string email)
        {
            var command = new CreateUserCommand
            {
                FullName = "John Doe",
                UserName = "johndoe",
                Email = email,
                Password = "Password123!"
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "Email");
        }

        [Fact]
        public void ShortPassword_ShouldHaveValidationError()
        {
            var command = new CreateUserCommand
            {
                FullName = "John Doe",
                UserName = "johndoe",
                Email = "john@example.com",
                Password = "123"
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "Password");
        }
    }
}
