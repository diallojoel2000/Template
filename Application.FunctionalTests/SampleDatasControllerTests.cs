using System.Net;
using System.Net.Http.Json;
using Application.Common.Models;
using Application.SampleEntities.Commands;
using Application.SampleEntities.Queries;
using Application.IntegrationTests.Setup;
using FluentAssertions;
using Domain.Entities;
using System.Net.Http.Headers;

namespace Application.IntegrationTests
{
    public class SampleDatasControllerTests : Testing
    {
        public SampleDatasControllerTests(TestingFixture fixture) : base(fixture)
        {
        }

        [Fact]
        public async Task CreateSampleEntity_ReturnsSuccess()
        {
            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = "Test Description"
            };

            var response = await _client.PostAsJsonAsync("/SampleDatas", command);
            var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            responseDto.Should().NotBeNull();
            responseDto!.IsSuccess.Should().BeTrue();
            responseDto.DisplayMessage.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task CreateSampleEntity_WithEmptyName_ReturnsBadRequest()
        {
            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var command = new CreateSampleEntityCommand
            {
                Name = "",
                Description = "Test Description"
            };

            var response = await _client.PostAsJsonAsync("/SampleDatas", command);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CreateSampleEntity_WithEmptyDescription_ReturnsBadRequest()
        {
            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = ""
            };

            var response = await _client.PostAsJsonAsync("/SampleDatas", command);

            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
        [Fact]
        public async Task CreateSampleEntityDuplicate_ReturnsSuccess()
        {
            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            // _context.SampleEntities.Add(new SampleEntity { Name = "Test Name", Description = "Test Description" });
            // await _context.SaveChangesAsync(default);
            var command = new CreateSampleEntityCommand
            {
                Name = "Test Name",
                Description = "Test Description"
            };

            var response = await _client.PostAsJsonAsync("/SampleDatas", command);
            var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            responseDto.Should().NotBeNull();
            responseDto!.IsSuccess.Should().BeTrue();
            responseDto.DisplayMessage.Should().NotBeNullOrEmpty();
        }

        [Fact]
        public async Task GetSampleEntities_ReturnsEntities()
        {
            // Arrange: Add entity directly to DB
            var sample = new SampleEntity
            {
                Name = "Test Name",
                Description = "Test Description"
            };
            _context.SampleEntities.Add(sample);
            await _context.SaveChangesAsync(default);

            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/SampleDatas");
            var entities = await response.Content.ReadFromJsonAsync<List<SampleEntityDto>>();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            entities.Should().NotBeNull();
            entities!.Count.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task UpdateSampleEntity_ReturnsSuccess()
        {
            // Arrange: Add entity directly to DB
            var sample = new SampleEntity
            {
                Name = "Original Name",
                Description = "Original Description"
            };
            _context.SampleEntities.Add(sample);
            await _context.SaveChangesAsync(default);

            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var encryptedId = _encryptionService.UrlSafeEncryptAes(sample.Id.ToString());
            var updateCommand = new UpdateSampleEntityCommand
            {
                Id = encryptedId,
                Name = "Updated Name",
                Description = "Updated Description"
            };

            // Act
            var response = await _client.PutAsJsonAsync("/SampleDatas", updateCommand);
            var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            responseDto.Should().NotBeNull();
            responseDto!.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task DeleteSampleEntity_ReturnsSuccess()
        {
            // Arrange: Add entity directly to DB
            var sample = new SampleEntity
            {
                Name = "To Delete",
                Description = "To Delete"
            };
            _context.SampleEntities.Add(sample);
            await _context.SaveChangesAsync(default);

            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var encryptedId = _encryptionService.UrlSafeEncryptAes(sample.Id.ToString());

            // Act
            var response = await _client.DeleteAsync($"/SampleDatas/{encryptedId}");
            var responseDto = await response.Content.ReadFromJsonAsync<ResponseDto>();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            responseDto.Should().NotBeNull();
            responseDto!.IsSuccess.Should().BeTrue();
        }

        [Fact]
        public async Task GetSampleEntitiesPaged_ReturnsPagedEntities()
        {
            // Arrange: Add multiple entities
            for (int i = 0; i < 5; i++)
            {
                _context.SampleEntities.Add(new SampleEntity { Name = $"Paged {i}", Description = $"Desc {i}" });
            }
            await _context.SaveChangesAsync(default);

            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await _client.GetAsync("/SampleDatas/Paged?pageNumber=1&pageSize=5");
           
            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task GetSampleEntityById_Returns()
        {
            // Arrange: Add multiple entities
            var sample = new SampleEntity
            {
                Name = "To Delete",
                Description = "To Delete"
            };
            _context.SampleEntities.Add(sample);
            await _context.SaveChangesAsync(default);

            var token = await GetToken();
            _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            var encryptedId = _encryptionService.UrlSafeEncryptAes(sample.Id.ToString());
            // Act
            var response = await _client.GetAsync($"/SampleDatas/{encryptedId}");
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var entities = await response.Content.ReadFromJsonAsync<SampleEntityDto>();
            entities.Should().NotBeNull();
        }
    }
}
