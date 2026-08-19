using System.Net;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Tablu.Api;
using Tablu.Api.Common;
using Xunit;

namespace Tablu.IntegrationTests
{
    public class HealthEndpointTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public HealthEndpointTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task GetHealth_ShouldReturnSuccessAndHealthyStatus()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/health");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var content = await response.Content.ReadFromJsonAsync<ApiResponse<string>>();
            content.Should().NotBeNull();
            content!.Succeeded.Should().BeTrue();
            content.Data.Should().Be("Healthy");
        }

        [Fact]
        public async Task GetDbHealth_ShouldReturnStructuredResponse()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/health/db");

            // Assert
            // It could be OK or ServiceUnavailable depending on PostgreSQL setup, but must return our standard schema
            response.StatusCode.Should().Match(x => x == HttpStatusCode.OK || x == HttpStatusCode.ServiceUnavailable);

            var content = await response.Content.ReadFromJsonAsync<ApiResponse<string>>();
            content.Should().NotBeNull();
            if (response.StatusCode == HttpStatusCode.OK)
            {
                content!.Succeeded.Should().BeTrue();
                content.Data.Should().Be("Connected");
            }
            else
            {
                content!.Succeeded.Should().BeFalse();
                content.Message.Should().Contain("Failed to connect to the database");
            }
        }

        [Fact]
        public async Task GetMockError_ShouldReturnBadRequestAndExceptionMessage()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/health/error");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var content = await response.Content.ReadFromJsonAsync<ApiResponse<object>>();
            content.Should().NotBeNull();
            content!.Succeeded.Should().BeFalse();
            content.Message.Should().Contain("This is a mock domain exception");
        }
    }
}
