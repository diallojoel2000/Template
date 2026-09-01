using Application.Common.Interfaces;
using Application.SampleEntities.Commands;
using Domain.Entities;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace Application.UnitTest.SampleEntities.Commands.Create
{
    public class CreateSampleRequestHandlerTests
    {
        private readonly Mock<IApplicationDbContext> _contextMock;
        private readonly Mock<DbSet<SampleEntity>> _dbSetMock;
        private readonly CreateSampleRequestHandler _handler;

        public CreateSampleRequestHandlerTests()
        {
            _contextMock = new Mock<IApplicationDbContext>();
            _dbSetMock = new Mock<DbSet<SampleEntity>>();
            
            _contextMock.Setup(c => c.SampleEntities).Returns(_dbSetMock.Object);
            _contextMock.Setup(c => c.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);
            
            _handler = new CreateSampleRequestHandler(_contextMock.Object);
        }

        [Fact]
        public async Task Handle_ShouldAddEntityAndSaveChanges()
        {
            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = "Test Description"
            };

            var result = await _handler.Handle(command, CancellationToken.None);

            _dbSetMock.Verify(m => m.Add(It.Is<SampleEntity>(e => 
                e.Name == command.Name && 
                e.Description == command.Description)), Times.Once);
            
            _contextMock.Verify(c => c.SaveChangesAsync(CancellationToken.None), Times.Once);

            result.Should().NotBeNull();
            result.DisplayMessage.Should().Be("Record has been added successfully");
        }
    }
}
