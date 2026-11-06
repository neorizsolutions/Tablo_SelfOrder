using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;
using Tablo.Application.PlatformAdmin;
using Tablo.Infrastructure.Services.Logging;
using Xunit;
using System.Collections.Generic;

namespace Tablo.UnitTests.Services.Logging
{
    public class AwsCloudWatchExceptionLogServiceTests
    {
        [Fact]
        public async Task GetExceptionLogsAsync_MissingCredentials_ThrowsNotSupportedException()
        {
            // Arrange
            var inMemorySettings = new Dictionary<string, string?> {
                {"AWS_LOG_READER_ACCESS_KEY_ID", ""},
                {"AWS_LOG_READER_SECRET_ACCESS_KEY", ""}
            };

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(inMemorySettings)
                .Build();

            var logger = new Mock<ILogger<AwsCloudWatchExceptionLogService>>();
            var service = new AwsCloudWatchExceptionLogService(configuration, logger.Object);
            var query = new GetExceptionLogsQuery { Page = 1, PageSize = 10 };

            // Act & Assert
            var exception = await Assert.ThrowsAsync<NotSupportedException>(() => service.GetExceptionLogsAsync(query, CancellationToken.None));
            Assert.Equal("Centralized exception logging is pending AWS CloudWatch infrastructure configuration.", exception.Message);
        }
    }
}
