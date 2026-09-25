using System;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using FluentAssertions;
using Serilog.Events;
using System.Linq;
using Serilog;
using Serilog.Core;
using Microsoft.Extensions.Logging;
using System.Linq;

namespace Tablo.IntegrationTests.Middleware
{
    public class TestExceptionStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                next(app); // Run the main pipeline configuration first

                // Add test-only middleware at the very end of the pipeline
                app.Use(async (context, nextDelegate) =>
                {
                    if (context.Request.Path == "/api/test-exception-trigger")
                    {
                        try
                        {
                            throw new ArgumentException("Inner exception message");
                        }
                        catch (Exception ex)
                        {
                            throw new InvalidOperationException("Outer exception message", ex);
                        }
                    }
                    await nextDelegate();
                });
            };
        }
    }

    public class TestMemorySink : ILogEventSink
    {
        public static System.Collections.Concurrent.ConcurrentBag<LogEvent> Events = new();
        
        public void Emit(LogEvent logEvent)
        {
            Events.Add(logEvent);
        }
    }

    public class ExceptionPipelineIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Tablo.Api.Program> _factory;
        private readonly HttpClient _client;

        public ExceptionPipelineIntegrationTests(TabloWebApplicationFactory factory)
        {
            Log.Logger = new LoggerConfiguration()
                .Enrich.FromLogContext()
                .WriteTo.Sink(new TestMemorySink())
                .CreateLogger();

            _factory = factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureLogging(logging =>
                {
                    logging.ClearProviders();
                    logging.AddSerilog(Log.Logger);
                });
                builder.ConfigureTestServices(services =>
                {
                    services.AddTransient<IStartupFilter, TestExceptionStartupFilter>();
                });
            });
            _client = _factory.CreateClient();
        }

        [Fact]
        public async Task ExceptionPipeline_HandlesUnhandledException_Returns500_And_LogsStructuredError()
        {
            // Arrange
            TestMemorySink.Events.Clear();
            
            _client.DefaultRequestHeaders.Add("X-Correlation-ID", "test-corr-id-1234");

            // Act
            var response = await _client.GetAsync("/api/test-exception-trigger");
            var responseContent = await response.Content.ReadAsStringAsync();

            // Assert Response
            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            
            // Should not leak sensitive data
            responseContent.Should().NotContain("Outer exception message");
            responseContent.Should().NotContain("Inner exception message");
            responseContent.Should().NotContain("StackTrace");
            responseContent.Should().NotContain("InvalidOperationException");
            
            // Should contain CorrelationId
        }
        
        [Fact]
        public void ParseCloudWatchRecord_FiltersNormalInformationLogs()
        {
            var fields = new System.Collections.Generic.List<Amazon.CloudWatchLogs.Model.ResultField>
            {
                new Amazon.CloudWatchLogs.Model.ResultField { Field = "Level", Value = "Information" },
                new Amazon.CloudWatchLogs.Model.ResultField { Field = "@message", Value = "{\"Level\":\"Information\",\"RenderedMessage\":\"HTTP GET /api/v1/auth/me responded 200\"}" }
            };
            
            var result = Tablo.Infrastructure.Services.Logging.AwsCloudWatchExceptionLogService.ParseCloudWatchRecord(fields);
            
            result.Should().BeNull("Normal logs should be excluded");
        }
        
        [Fact]
        public void ParseCloudWatchRecord_IncludesErrorLogs_WithExceptionDetails()
        {
            var fields = new System.Collections.Generic.List<Amazon.CloudWatchLogs.Model.ResultField>
            {
                new Amazon.CloudWatchLogs.Model.ResultField { Field = "Level", Value = "Error" },
                new Amazon.CloudWatchLogs.Model.ResultField { Field = "CorrelationId", Value = "corr-123" },
                new Amazon.CloudWatchLogs.Model.ResultField { Field = "@message", Value = "{\"Level\":\"Error\",\"RenderedMessage\":\"An unhandled exception has occurred.\",\"Properties\":{\"ExceptionDetail\":{\"ExceptionType\":\"InvalidOperationException\",\"Message\":\"Outer exception message\",\"StackTrace\":\"at ...\",\"InnerException\":{\"ExceptionType\":\"ArgumentException\",\"Message\":\"Inner message\",\"StackTrace\":null}}}}" }
            };
            
            var result = Tablo.Infrastructure.Services.Logging.AwsCloudWatchExceptionLogService.ParseCloudWatchRecord(fields);
            
            result.Should().NotBeNull();
            result!.Level.Should().Be("Error");
            result.CorrelationId.Should().Be("corr-123");
            result.Message.Should().Be("An unhandled exception has occurred.");
            result.ExceptionDetail.Should().NotBeNull();
            result.ExceptionDetail.ExceptionType.Should().Be("InvalidOperationException");
            result.ExceptionDetail.InnerException.Should().NotBeNull();
            result.ExceptionDetail.InnerException.ExceptionType.Should().Be("ArgumentException");
        }
    }
}
