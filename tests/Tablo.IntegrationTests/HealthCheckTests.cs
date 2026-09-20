using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using FluentAssertions;

namespace Tablo.IntegrationTests
{
    public class HealthCheckTests : IClassFixture<WebApplicationFactory<Tablo.Api.Program>>
    {
        private readonly WebApplicationFactory<Tablo.Api.Program> _factory;

        public HealthCheckTests(WebApplicationFactory<Tablo.Api.Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Liveness_ReturnsHealthyAndOk()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/health/live");
            var content = await response.Content.ReadAsStringAsync();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            content.Should().Contain("\"status\":\"Healthy\"");
            content.Should().NotContain("Exception");
            content.Should().NotContain("ConnectionString");
        }

        [Fact]
        public async Task Readiness_ReturnsHealthyAndOk_WhenDatabaseIsAvailable()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/health/ready");
            var content = await response.Content.ReadAsStringAsync();

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            content.Should().Contain("\"status\":\"Healthy\"");
            content.Should().Contain("ApplicationDbContext");
            content.Should().NotContain("Exception");
            content.Should().NotContain("ConnectionString");
        }
    }
}
