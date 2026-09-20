using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using FluentAssertions;
using System;
using System.Text.Json;
using Tablo.Api.Common;

namespace Tablo.IntegrationTests.Middleware
{
    public class CorrelationIdTests : IClassFixture<WebApplicationFactory<Tablo.Api.Program>>
    {
        private readonly WebApplicationFactory<Tablo.Api.Program> _factory;

        public CorrelationIdTests(WebApplicationFactory<Tablo.Api.Program> factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Request_WithoutCorrelationId_GeneratesNewIdAndReturnsInHeader()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            // Call a health check or public endpoint
            var response = await client.GetAsync("/health/live");

            // Assert
            response.IsSuccessStatusCode.Should().BeTrue();
            response.Headers.Contains("X-Correlation-ID").Should().BeTrue();
            
            var correlationId = response.Headers.GetValues("X-Correlation-ID").GetEnumerator();
            correlationId.MoveNext().Should().BeTrue();
            Guid.TryParse(correlationId.Current, out _).Should().BeTrue("Because the generated ID should be a valid GUID");
        }

        [Fact]
        public async Task Request_WithCorrelationId_PreservesIdAndReturnsInHeader()
        {
            // Arrange
            var client = _factory.CreateClient();
            var expectedId = "custom-test-correlation-id-123";
            var request = new HttpRequestMessage(HttpMethod.Get, "/health/live");
            request.Headers.Add("X-Correlation-ID", expectedId);

            // Act
            var response = await client.SendAsync(request);

            // Assert
            response.IsSuccessStatusCode.Should().BeTrue();
            response.Headers.Contains("X-Correlation-ID").Should().BeTrue();
            
            var correlationId = response.Headers.GetValues("X-Correlation-ID").GetEnumerator();
            correlationId.MoveNext().Should().BeTrue();
            correlationId.Current.Should().Be(expectedId);
        }
    }
}
