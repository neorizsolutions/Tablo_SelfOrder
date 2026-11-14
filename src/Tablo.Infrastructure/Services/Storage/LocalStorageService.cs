using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Tablo.Application.Common.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Tablo.Infrastructure.Services.Storage
{
    public class LocalStorageService : IStorageService
    {
        private readonly string _localPath;
        private readonly ILogger<LocalStorageService> _logger;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public LocalStorageService(IConfiguration configuration, ILogger<LocalStorageService> logger, IHttpContextAccessor httpContextAccessor)
        {
            _logger = logger;
            _httpContextAccessor = httpContextAccessor;
            var localPathSetting = configuration["Storage:LocalPath"] ?? "uploads/s3-simulator";
            // Make the path relative to the solution directory (two levels up from src/Tablo.Api in typical execution)
            _localPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "..", "..", localPathSetting));
        }

        public async Task<string> UploadFileAsync(Stream fileStream, string fileName, string contentType, string prefix, CancellationToken cancellationToken = default)
        {
            var objectKey = $"{prefix.TrimEnd('/')}/{fileName}";
            
            // Normalize path for Windows/Linux
            var normalizedKey = objectKey.Replace('/', Path.DirectorySeparatorChar);
            var fullPath = Path.Combine(_localPath, normalizedKey);
            var directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            using (var fileStreamOutput = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                await fileStream.CopyToAsync(fileStreamOutput, cancellationToken);
            }

            return objectKey;
        }

        public Task DeleteFileAsync(string fileUrl, CancellationToken cancellationToken = default)
        {
            try
            {
                string objectKey = fileUrl;
                if (fileUrl.StartsWith("/local-s3/"))
                {
                    objectKey = fileUrl.Substring("/local-s3/".Length);
                }

                var normalizedKey = objectKey.Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.Combine(_localPath, normalizedKey);
                
                var existsBefore = File.Exists(fullPath);
                if (existsBefore)
                {
                    File.Delete(fullPath);
                }
                var existsAfter = File.Exists(fullPath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Error deleting local file. Url: {Url}", fileUrl);
                throw new Tablo.Domain.Exceptions.DomainException("Failed to delete local image.");
            }
            
            return Task.CompletedTask;
        }

        public Task<string> GetPresignedUrlAsync(string objectKey, TimeSpan expiration, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrEmpty(objectKey))
            {
                return Task.FromResult(string.Empty);
            }

            if (objectKey.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || objectKey.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || objectKey.StartsWith("/"))
            {
                return Task.FromResult(objectKey);
            }

            var request = _httpContextAccessor.HttpContext?.Request;
            if (request != null)
            {
                var baseUrl = $"{request.Scheme}://{request.Host.Value}";
                return Task.FromResult($"{baseUrl}/local-s3/{objectKey}");
            }

            return Task.FromResult($"/local-s3/{objectKey}");
        }
    }
}
