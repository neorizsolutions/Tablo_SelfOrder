using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Infrastructure.Services.Storage
{
    public class S3StorageService : IStorageService
    {
        private readonly IAmazonS3 _s3Client;
        private readonly string _bucketName;
        private readonly ILogger<S3StorageService> _logger;
        private readonly IMemoryCache _cache;

        public S3StorageService(IConfiguration configuration, ILogger<S3StorageService> logger, IMemoryCache cache)
        {
            _logger = logger;
            _cache = cache;
            _bucketName = configuration["S3:BucketName"]
                          ?? configuration["S3__BucketName"]
                          ?? string.Empty;

            var regionString = configuration["AWS:Region"]
                               ?? configuration["AWS_REGION"]
                               ?? "ap-south-1";
            var region = RegionEndpoint.GetBySystemName(regionString);

            try
            {
                // Support both conventional .NET config keys (AWS:AccessKey) and
                // standard AWS env var names (AWS_ACCESS_KEY_ID) that are loaded
                // directly into environment variables by Program.cs.
                var accessKey = configuration["AWS:AccessKey"]
                                ?? Environment.GetEnvironmentVariable("AWS_ACCESS_KEY_ID");
                var secretKey = configuration["AWS:SecretKey"]
                                ?? Environment.GetEnvironmentVariable("AWS_SECRET_ACCESS_KEY");
                // Session token is REQUIRED when the access key starts with ASIA (STS temporary credentials).
                var sessionToken = configuration["AWS:SessionToken"]
                                   ?? Environment.GetEnvironmentVariable("AWS_SESSION_TOKEN");

                if (!string.IsNullOrEmpty(accessKey) && !string.IsNullOrEmpty(secretKey))
                {
                    Amazon.Runtime.AWSCredentials credentials;

                    if (!string.IsNullOrEmpty(sessionToken))
                    {
                        // STS temporary credentials — must supply the session token.
                        credentials = new Amazon.Runtime.SessionAWSCredentials(accessKey, secretKey, sessionToken);
                        _logger.LogInformation("S3 client initialized with STS temporary credentials (session token present).");
                    }
                    else
                    {
                        // Long-term IAM user credentials.
                        credentials = new Amazon.Runtime.BasicAWSCredentials(accessKey, secretKey);
                        _logger.LogInformation("S3 client initialized with long-term IAM credentials.");
                    }

                    _s3Client = new AmazonS3Client(credentials, region);
                }
                else
                {
                    // Fall back to the SDK's default credential chain (IAM role, instance profile, etc.).
                    _logger.LogInformation("No explicit AWS credentials found; using SDK default credential chain.");
                    _s3Client = new AmazonS3Client(region);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to initialize AmazonS3Client. This is expected if AWS credentials are not configured locally.");
                _s3Client = new AmazonS3Client("dummy", "dummy", region);
            }
        }

        public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, string prefix, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(_bucketName))
            {
                throw new Tablo.Domain.Exceptions.DomainException("Image storage is not configured.");
            }

            var objectKey = $"{prefix.TrimEnd('/')}/{fileName}";

            var putRequest = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = objectKey,
                InputStream = fileStream,
                ContentType = contentType,
                // Disable payload signing if you are having issues with large files or just use default.
            };

            try
            {
                await _s3Client.PutObjectAsync(putRequest, cancellationToken);
                
                // Return the object key instead of a public URL.
                return objectKey;
            }
            catch (AmazonS3Exception ex) when (ex.Message.Contains("expired"))
            {
                _logger.LogError(ex, "S3 token expired while uploading file. Key: {Key}", objectKey);
                throw new Tablo.Domain.Exceptions.DomainException("Failed to upload image. Storage service credentials have expired. Please try again later.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error uploading file to S3. Key: {Key}", objectKey);
                throw new Tablo.Domain.Exceptions.DomainException("Failed to upload image to storage service.");
            }
        }

        public async Task DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(_bucketName) || string.IsNullOrEmpty(fileUrl))
            {
                return;
            }

            // Extract the object key from the URL.
            // Example URL: https://my-bucket.s3.ap-south-1.amazonaws.com/restaurants/123/menu/456/image.jpg
            try
            {
                string objectKey = fileUrl;
                if (fileUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || fileUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var uri = new Uri(fileUrl);
                    // uri.AbsolutePath starts with '/' so trim it to get the object key.
                    objectKey = uri.AbsolutePath.TrimStart('/');
                }

                var deleteRequest = new DeleteObjectRequest
                {
                    BucketName = _bucketName,
                    Key = objectKey
                };

                await _s3Client.DeleteObjectAsync(deleteRequest, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error deleting file from S3. Url: {Url}", fileUrl);
                throw new Tablo.Domain.Exceptions.DomainException("Failed to delete image from storage.");
            }
        }

        public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(_bucketName) || string.IsNullOrEmpty(objectKey))
            {
                return Task.FromResult(string.Empty);
            }
            
            if (Uri.TryCreate(objectKey, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var path = uri.AbsolutePath.TrimStart('/');
                var restaurantIdx = path.IndexOf("restaurants/", StringComparison.OrdinalIgnoreCase);
                if (restaurantIdx >= 0)
                {
                    objectKey = Uri.UnescapeDataString(path.Substring(restaurantIdx));
                }
                else
                {
                    var expectedHost = $"{_bucketName}.s3";
                    if (!uri.Host.StartsWith(expectedHost + ".", StringComparison.OrdinalIgnoreCase) ||
                        !uri.Host.EndsWith(".amazonaws.com", StringComparison.OrdinalIgnoreCase))
                        return Task.FromResult(objectKey);

                    objectKey = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
                }
            }

            string cacheKey = $"tablo:s3-presigned-url:{objectKey}";
            if (_cache.TryGetValue(cacheKey, out string? cachedUrl) && !string.IsNullOrEmpty(cachedUrl))
            {
                return Task.FromResult(cachedUrl);
            }

            try
            {
                var request = new GetPreSignedUrlRequest
                {
                    BucketName = _bucketName,
                    Key = objectKey,
                    Expires = DateTime.UtcNow.Add(expiration)
                };

                var url = _s3Client.GetPreSignedURL(request);
                
                // Leave time for clients to fetch the image before the signature expires.
                if (expiration > TimeSpan.FromMinutes(5))
                    _cache.Set(cacheKey, url, expiration - TimeSpan.FromMinutes(5));
                
                return Task.FromResult(url);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating presigned URL for key: {Key}", objectKey);
                return Task.FromResult(string.Empty);
            }
        }
    }
}
