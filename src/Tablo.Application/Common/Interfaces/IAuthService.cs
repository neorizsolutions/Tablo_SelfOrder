using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Auth.Commands.RefreshToken;
using Tablo.Application.Auth.Queries.GetCurrentUser;

namespace Tablo.Application.Common.Interfaces
{
    public interface IAuthService
    {
        Task<LoginResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default);
        Task<LoginResponse> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken = default);
        Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken = default);
        Task RevokeTokenAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default);
        Task<MeResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default);
    }
}
