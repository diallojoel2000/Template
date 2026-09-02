using Application.Common.Interfaces;
using Application.Roles.Commands;
using Domain.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Application.UnitTest.Roles.Commands.CreateRole
{
    public class CreateRoleCommandValidatorTests
    {
        private readonly Mock<IApplicationDbContext> _contextMock;

        public CreateRoleCommandValidatorTests()
        {
            _contextMock = new Mock<IApplicationDbContext>();
        }

        private static Mock<DbSet<T>> CreateMockDbSet<T>(List<T> sourceList) where T : class
        {
            var queryable = sourceList.AsQueryable();
            var dbSetMock = new Mock<DbSet<T>>();
            dbSetMock.As<IQueryable<T>>().Setup(m => m.Provider).Returns(queryable.Provider);
            dbSetMock.As<IQueryable<T>>().Setup(m => m.Expression).Returns(queryable.Expression);
            dbSetMock.As<IQueryable<T>>().Setup(m => m.ElementType).Returns(queryable.ElementType);
            dbSetMock.As<IQueryable<T>>().Setup(m => m.GetEnumerator()).Returns(() => queryable.GetEnumerator());
            return dbSetMock;
        }

        [Fact]
        public void ValidRoleName_ShouldNotHaveValidationError()
        {
            var dbSetMock = CreateMockDbSet(new List<AppRole>());
            _contextMock.Setup(c => c.AppRoles).Returns(dbSetMock.Object);

            var validator = new CreateRoleCommandValidator(_contextMock.Object);
            var command = new CreateRoleCommand { RoleName = "NewRole" };

            var result = validator.Validate(command);
            result.IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void EmptyRoleName_ShouldHaveValidationError(string? roleName)
        {
            var dbSetMock = CreateMockDbSet(new List<AppRole>());
            _contextMock.Setup(c => c.AppRoles).Returns(dbSetMock.Object);

            var validator = new CreateRoleCommandValidator(_contextMock.Object);
            var command = new CreateRoleCommand { RoleName = roleName! };

            var result = validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.PropertyName == "RoleName");
        }

        [Fact]
        public void DuplicateRoleName_ShouldHaveValidationError()
        {
            var dbSetMock = CreateMockDbSet(new List<AppRole> { new AppRole { Name = "ExistingRole" } });
            _contextMock.Setup(c => c.AppRoles).Returns(dbSetMock.Object);

            var validator = new CreateRoleCommandValidator(_contextMock.Object);
            var command = new CreateRoleCommand { RoleName = "ExistingRole" };

            var result = validator.Validate(command);
            result.IsValid.Should().BeFalse();
            result.Errors.Should().Contain(e => e.ErrorMessage == "Role name must be unique");
        }
    }
}
