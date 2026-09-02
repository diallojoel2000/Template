using Application.Authentication.Commands;
using Application.Authentication.Commands.RefreshToken;
using FluentAssertions;

namespace Application.UnitTest.Authentication.Commands.RefreshToken
{
    public class RefreshTokenCommandValidatorTests
    {
        private readonly RefreshTokenCommandValidator _validator;

        public RefreshTokenCommandValidatorTests()
        {
            _validator = new RefreshTokenCommandValidator();
        }

        [Fact]
        public void ValidToken_ShouldNotHaveValidationError()
        {
            var command = new RefreshTokenCommand
            {
                Token = "valid-token-string"
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void EmptyToken_ShouldHaveValidationError(string? token)
        {
            var command = new RefreshTokenCommand
            {
                Token = token
            };

            var result = _validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "Token");
        }
    }
}
