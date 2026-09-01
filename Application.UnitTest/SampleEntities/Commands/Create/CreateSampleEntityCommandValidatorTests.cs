using Application.SampleEntities.Commands;
using FluentAssertions;

namespace Application.UnitTest.SampleEntities.Commands.Create
{
    public class CreateSampleEntityCommandValidatorTests
    {
        private readonly CreateSampleEntityCommandValidator _validator;

        public CreateSampleEntityCommandValidatorTests()
        {
            _validator = new CreateSampleEntityCommandValidator();
        }

        [Fact]
        public void ValidCommand_ShouldNotHaveAnyErrors()
        {
            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = "Test Description"
            };

            var result = _validator.Validate(command);

            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void EmptyName_ShouldHaveValidationError(string? name)
        {
            var command = new CreateSampleEntityCommand
            {
                Name = name,
                Description = "Test Description"
            };

            var result = _validator.Validate(command);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "Name");
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void EmptyDescription_ShouldHaveValidationError(string? description)
        {
            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = description
            };

            var result = _validator.Validate(command);

            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "Description");
        }
    }
}
