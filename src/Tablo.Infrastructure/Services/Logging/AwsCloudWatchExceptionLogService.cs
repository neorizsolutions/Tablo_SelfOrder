using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Amazon.CloudWatchLogs;
using Amazon.CloudWatchLogs.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Tablo.Application.Common.Models;
using Tablo.Application.PlatformAdmin;

namespace Tablo.Infrastructure.Services.Logging
{
    public class AwsCloudWatchExceptionLogService : IExceptionLogService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<AwsCloudWatchExceptionLogService> _logger;

        public AwsCloudWatchExceptionLogService(IConfiguration configuration, ILogger<AwsCloudWatchExceptionLogService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<PagedResponse<ExceptionLogResponse>> GetExceptionLogsAsync(GetExceptionLogsQuery query, CancellationToken cancellationToken = default)
        {
            var readerAccessKey = _configuration["AWS_LOG_READER_ACCESS_KEY_ID"];
            var readerSecretKey = _configuration["AWS_LOG_READER_SECRET_ACCESS_KEY"];
            var regionString = _configuration["AWS__Region"] ?? "ap-south-1";

            if (string.IsNullOrEmpty(readerAccessKey) || string.IsNullOrEmpty(readerSecretKey))
            {
                throw new NotSupportedException("Centralized exception logging is pending AWS CloudWatch infrastructure configuration.");
            }

            var region = Amazon.RegionEndpoint.GetBySystemName(regionString);
            var credentials = new Amazon.Runtime.BasicAWSCredentials(readerAccessKey, readerSecretKey);

            try
            {
                using var client = new AmazonCloudWatchLogsClient(credentials, region);

                // Use CloudWatch Logs Insights query for robust filtering and pagination
                var logGroupName = "/tablo/production/api";

                var queryString = "fields @timestamp, @message, Level, CorrelationId, HttpMethod, RequestPath, StatusCode, UserId, Role, RestaurantId, ExceptionType | filter (@message like /\"Level\":\"Error\"/ or @message like /\"Level\":\"Fatal\"/ or ispresent(ExceptionType) or ispresent(ExceptionDetail)) | sort @timestamp desc";
                
                if (!string.IsNullOrEmpty(query.CorrelationId))
                {
                    queryString += $" | filter CorrelationId = '{query.CorrelationId}'";
                }

                var startTime = query.StartDate ?? DateTime.UtcNow.AddDays(-7);
                var endTime = query.EndDate ?? DateTime.UtcNow;

                var startQueryRequest = new StartQueryRequest
                {
                    LogGroupName = logGroupName,
                    StartTime = ((DateTimeOffset)startTime).ToUnixTimeSeconds(),
                    EndTime = ((DateTimeOffset)endTime).ToUnixTimeSeconds(),
                    QueryString = queryString,
                    Limit = query.PageSize // Simple pagination by limit for now (Insights doesn't support strict offset pagination easily without complex logic, but we fetch Page * PageSize)
                };
                
                startQueryRequest.Limit = query.Page * query.PageSize;

                var startQueryResponse = await client.StartQueryAsync(startQueryRequest, cancellationToken);
                var queryId = startQueryResponse.QueryId;

                GetQueryResultsResponse queryResults;
                do
                {
                    await Task.Delay(200, cancellationToken);
                    queryResults = await client.GetQueryResultsAsync(new GetQueryResultsRequest { QueryId = queryId }, cancellationToken);
                } while (queryResults.Status == QueryStatus.Running || queryResults.Status == QueryStatus.Scheduled);

                var items = new List<ExceptionLogResponse>();

                // Skip previous pages in memory
                var pagedResults = queryResults.Results.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);

                foreach (var resultFieldList in pagedResults)
                {
                    var response = new ExceptionLogResponse();
                    var rawMessage = string.Empty;

                    foreach (var field in resultFieldList)
                    {
                        switch (field.Field)
                        {
                            case "@timestamp":
                                if (DateTime.TryParse(field.Value, out var ts)) response.TimestampUtc = ts.ToUniversalTime();
                                break;
                            case "@message":
                                rawMessage = field.Value;
                                break;
                            case "Level":
                                response.Level = field.Value;
                                break;
                            case "CorrelationId":
                                response.CorrelationId = field.Value;
                                break;
                            case "HttpMethod":
                                response.HttpMethod = field.Value;
                                break;
                            case "RequestPath":
                                response.RequestPath = field.Value;
                                break;
                            case "StatusCode":
                                if (int.TryParse(field.Value, out var sc)) response.StatusCode = sc;
                                break;
                            case "UserId":
                                response.UserId = field.Value;
                                break;
                            case "Role":
                                response.Role = field.Value;
                                break;
                            case "RestaurantId":
                                response.RestaurantId = field.Value;
                                break;
                            case "ExceptionType":
                                response.ExceptionType = field.Value;
                                break;
                        }
                    }

                    // Extract safe message from JSON or fallback
                    try
                    {
                        var jsonDoc = JsonDocument.Parse(rawMessage);
                        
                        // Ensure Level is parsed if CloudWatch Insights missed it
                        if (string.IsNullOrEmpty(response.Level) && jsonDoc.RootElement.TryGetProperty("Level", out var levelElement))
                        {
                            response.Level = levelElement.GetString();
                        }
                        
                        if (jsonDoc.RootElement.TryGetProperty("RenderedMessage", out var msgElement) || jsonDoc.RootElement.TryGetProperty("MessageTemplate", out msgElement))
                        {
                            response.Message = msgElement.GetString() ?? rawMessage;
                        }
                        else
                        {
                            response.Message = rawMessage;
                        }

                        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                        
                        if (jsonDoc.RootElement.TryGetProperty("Properties", out var propsElement))
                        {
                            if (propsElement.TryGetProperty("ExceptionDetail", out var exDetailElement))
                            {
                                response.ExceptionDetail = JsonSerializer.Deserialize<ExceptionDetail>(exDetailElement.GetRawText(), jsonOptions);
                            }
                            if (propsElement.TryGetProperty("TraceId", out var traceIdElement))
                            {
                                response.TraceId = traceIdElement.GetString();
                            }
                            if (propsElement.TryGetProperty("Environment", out var envElement))
                            {
                                response.Environment = envElement.GetString();
                            }
                        }
                        else 
                        {
                           if (jsonDoc.RootElement.TryGetProperty("ExceptionDetail", out var exDetailElement2))
                           {
                               response.ExceptionDetail = JsonSerializer.Deserialize<ExceptionDetail>(exDetailElement2.GetRawText(), jsonOptions);
                           }
                           if (jsonDoc.RootElement.TryGetProperty("TraceId", out var traceIdElement2))
                           {
                               response.TraceId = traceIdElement2.GetString();
                           }
                           if (jsonDoc.RootElement.TryGetProperty("Environment", out var envElement2))
                           {
                               response.Environment = envElement2.GetString();
                           }
                        }
                    }
                    catch
                    {
                        response.Message = rawMessage;
                    }

                    // STRICT BACKEND CLASSIFICATION RULE
                    // Only yield genuine exception/error events.
                    var isError = string.Equals(response.Level, "Error", StringComparison.OrdinalIgnoreCase) || 
                                  string.Equals(response.Level, "Fatal", StringComparison.OrdinalIgnoreCase);
                    
                    var hasExceptionInfo = response.ExceptionDetail != null || !string.IsNullOrEmpty(response.ExceptionType);
                    
                    if (!isError && !hasExceptionInfo)
                    {
                        continue; // Reject this log event (e.g. Information HTTP 200/204)
                    }

                    items.Add(response);
                }

                return new PagedResponse<ExceptionLogResponse>(items, -1, query.Page, query.PageSize); // Total count unknown without separate query
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve CloudWatch logs.");
                // Return empty instead of failing the request
                return new PagedResponse<ExceptionLogResponse>(new List<ExceptionLogResponse>(), 0, query.Page, query.PageSize);
            }
        }
    }
}
