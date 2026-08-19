using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Tablu.Api.Common;
using Tablu.Infrastructure.Persistence;

namespace Tablu.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    public class HealthController : ApiControllerBase
    {
        private readonly ApplicationDbContextInitializer _initializer;

        public HealthController(ApplicationDbContextInitializer initializer)
        {
            _initializer = initializer;
        }

        [HttpGet]
        public ActionResult<ApiResponse<string>> GetHealth()
        {
            return Ok(ApiResponse<string>.Success("Healthy", "API is functioning correctly."));
        }

        [HttpGet("db")]
        public async Task<ActionResult<ApiResponse<string>>> GetDbHealth()
        {
            var isConnected = await _initializer.TestConnectionAsync();

            if (isConnected)
            {
                return Ok(ApiResponse<string>.Success("Connected", "Database connection successful."));
            }

            return StatusCode(503, ApiResponse<string>.Failure("Failed to connect to the database."));
        }

        [HttpGet("error")]
        public ActionResult GetMockError()
        {
            throw new Tablu.Domain.Exceptions.DomainException("This is a mock domain exception triggered for testing the global exception handler.");
        }
    }
}
