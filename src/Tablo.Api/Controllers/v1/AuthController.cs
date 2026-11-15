using System.Threading.Tasks;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RefreshToken;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Auth.Queries.GetCurrentUser;
using Tablo.Application.Common.Interfaces;

namespace Tablo.Api.Controllers.v1
{
    [ApiVersion("1.0")]
    [EnableRateLimiting("AuthEndpoint")]
    public class AuthController : ApiControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponse<LoginResponse>>> Login([FromBody] LoginRequest request)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var response = await _authService.LoginAsync(request, ipAddress);
            return Ok(ApiResponse<LoginResponse>.Success(response, "Login successful."));
        }

        [HttpPost("register-owner")]
        public async Task<ActionResult<ApiResponse<LoginResponse>>> RegisterOwner([FromBody] RegisterOwnerRequest request)
        {
            var response = await _authService.RegisterOwnerAsync(request);
            return Ok(ApiResponse<LoginResponse>.Success(response, "Restaurant and owner registered successfully."));
        }

        [HttpPost("refresh")]
        public async Task<ActionResult<ApiResponse<LoginResponse>>> Refresh([FromBody] RefreshTokenRequest request)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var response = await _authService.RefreshTokenAsync(request, ipAddress);
            return Ok(ApiResponse<LoginResponse>.Success(response, "Token refreshed successfully."));
        }

        [HttpPost("revoke")]
        public async Task<ActionResult<ApiResponse<string>>> Revoke([FromBody] RevokeTokenRequest request)
        {
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            await _authService.RevokeTokenAsync(request.RefreshToken, ipAddress);
            return Ok(ApiResponse<string>.Success("Token revoked", "Refresh token revoked successfully."));
        }

        /// <summary>
        /// Returns safe information about the currently authenticated user.
        /// Requires a valid Bearer token. Returns 401 if unauthenticated.
        /// Never returns PasswordHash, refresh token data, or secrets.
        /// </summary>
        [HttpGet("me")]
        [Authorize]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<ActionResult<ApiResponse<MeResponse>>> Me()
        {
            var response = await _authService.GetCurrentUserAsync();
            return Ok(ApiResponse<MeResponse>.Success(response, "Current user retrieved successfully."));
        }
    }

    public record RevokeTokenRequest(string RefreshToken);
}
