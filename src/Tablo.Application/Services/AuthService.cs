using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RefreshToken;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Auth.Queries.GetCurrentUser;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Settings;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Exceptions;

namespace Tablo.Application.Services
{
    public class AuthService : IAuthService
    {
        private readonly IApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenGenerator _jwtTokenGenerator;
        private readonly JwtSettings _jwtSettings;
        private readonly ICurrentUser _currentUser;
        private readonly IRestaurantEntitlementService? _entitlementService;

        public AuthService(
            IApplicationDbContext context,
            IPasswordHasher passwordHasher,
            IJwtTokenGenerator jwtTokenGenerator,
            IOptions<JwtSettings> jwtSettings,
            ICurrentUser currentUser,
            IRestaurantEntitlementService? entitlementService = null)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _jwtTokenGenerator = jwtTokenGenerator;
            _jwtSettings = jwtSettings.Value;
            _currentUser = currentUser;
            _entitlementService = entitlementService;
        }

        public async Task<LoginResponse> LoginAsync(LoginRequest request, string? ipAddress, CancellationToken cancellationToken = default)
        {
            if (request == null || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            {
                throw new DomainException("Invalid email or password.");
            }
            var employee = await _context.Employees
                .IgnoreQueryFilters()
                .Include(e => e.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
                .Include(e => e.Restaurant)
                .FirstOrDefaultAsync(e => e.Email == request.Email, cancellationToken);

            if (employee == null || !_passwordHasher.VerifyPassword(request.Password, employee.PasswordHash))
            {
                throw new DomainException("Invalid email or password.");
            }

            if (!employee.IsActive)
            {
                throw new DomainException("User account is inactive.");
            }

            if (employee.RestaurantId != null && (employee.Restaurant is null || !employee.Restaurant.IsActive || employee.Restaurant.AccessStatus != Tablo.Domain.Enums.AccessStatus.Active))
            {
                throw new DomainException("Your restaurant account has been disabled by the platform administrator.");
            }

            var permissions = employee.Role.RolePermissions
                .Select(rp => rp.Permission.Name)
                .ToList();

            var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(employee, permissions);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshToken,
                ExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                EmployeeId = employee.Id,
                CreatedByIp = ipAddress,
                RestaurantId = employee.RestaurantId
            };

            await _context.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new LoginResponse(
                accessToken,
                refreshToken,
                expiresAt,
                new UserDto(employee.Id, employee.Username, employee.Email, employee.Role.Name),
                employee.Restaurant != null ? new TenantDto(employee.Restaurant.Id, employee.Restaurant.Name) : null,
                permissions
            );
        }

        public async Task<LoginResponse> RegisterOwnerAsync(RegisterOwnerRequest request, CancellationToken cancellationToken = default)
        {
            // Verify if email or username is already taken across all tenants
            var exists = await _context.Employees
                .IgnoreQueryFilters()
                .AnyAsync(e => e.Email == request.Email || e.Username == request.Username, cancellationToken);
            if (exists)
            {
                throw new DomainException("Username or Email is already taken.");
            }

            // Create Restaurant (Tenant)
            var restaurant = new Restaurant
            {
                Name = request.RestaurantName,
                QrToken = Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLower()
            };
            await _context.Restaurants.AddAsync(restaurant, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Provision all default modules for self-registered restaurant
            foreach (var mod in AppModules.All)
            {
                await _context.RestaurantModules.AddAsync(new RestaurantModule
                {
                    RestaurantId = restaurant.Id,
                    ModuleKey = mod,
                    IsEnabled = true
                }, cancellationToken);
            }
            await _context.SaveChangesAsync(cancellationToken);

            // Provision default RestaurantSettings
            var settings = new RestaurantSettings
            {
                RestaurantId = restaurant.Id,
                Currency = "INR",
                Timezone = "UTC"
            };
            await _context.RestaurantSettings.AddAsync(settings, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Find System Role RestaurantOwner (seeded globally, RestaurantId = null)
            var ownerRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == "RestaurantOwner" && r.RestaurantId == null, cancellationToken);

            if (ownerRole == null)
            {
                throw new DomainException("Default roles are not seeded.");
            }

            // Create Employee (Owner) linked to the new Restaurant
            var employee = new Employee
            {
                Username = request.Username,
                Email = request.Email,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                RestaurantId = restaurant.Id,
                RoleId = ownerRole.Id
            };
            await _context.Employees.AddAsync(employee, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            // Fetch owner permissions
            var permissions = await _context.RolePermissions
                .Include(rp => rp.Permission)
                .Where(rp => rp.RoleId == ownerRole.Id)
                .Select(rp => rp.Permission.Name)
                .ToListAsync(cancellationToken);

            var (accessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(employee, permissions);
            var refreshToken = _jwtTokenGenerator.GenerateRefreshToken();

            var refreshTokenEntity = new RefreshToken
            {
                Token = refreshToken,
                ExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                EmployeeId = employee.Id,
                RestaurantId = restaurant.Id
            };
            await _context.RefreshTokens.AddAsync(refreshTokenEntity, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new LoginResponse(
                accessToken,
                refreshToken,
                expiresAt,
                new UserDto(employee.Id, employee.Username, employee.Email, ownerRole.Name),
                new TenantDto(restaurant.Id, restaurant.Name),
                permissions
            );
        }

        public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress, CancellationToken cancellationToken = default)
        {
            var dbRefreshToken = await _context.RefreshTokens
                .IgnoreQueryFilters()
                .Include(rt => rt.Employee)
                    .ThenInclude(e => e.Role)
                        .ThenInclude(r => r.RolePermissions)
                            .ThenInclude(rp => rp.Permission)
                .Include(rt => rt.Employee)
                    .ThenInclude(e => e.Restaurant)
                .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken, cancellationToken);

            if (dbRefreshToken == null)
            {
                throw new DomainException("Invalid refresh token.");
            }

            if (dbRefreshToken.ExpiryTime <= DateTime.UtcNow)
            {
                throw new DomainException("Expired refresh token.");
            }

            if (dbRefreshToken.IsRevoked)
            {
                throw new DomainException("Revoked refresh token.");
            }

            // Validate matching AccessToken owner
            var principal = _jwtTokenGenerator.GetPrincipalFromExpiredToken(request.AccessToken);
            if (principal == null)
            {
                throw new DomainException("Invalid access token.");
            }

            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!Guid.TryParse(userIdClaim, out var userId) || userId != dbRefreshToken.EmployeeId)
            {
                throw new DomainException("Token mismatch.");
            }

            // Revoke old refresh token
            dbRefreshToken.IsRevoked = true;
            dbRefreshToken.RevokedByIp = ipAddress;
            dbRefreshToken.LastModifiedUtc = DateTime.UtcNow;

            // Generate new token pair
            var employee = dbRefreshToken.Employee;
            if (!employee.IsActive || (employee.RestaurantId != null &&
                (employee.Restaurant is null || !employee.Restaurant.IsActive ||
                    employee.Restaurant.AccessStatus != Tablo.Domain.Enums.AccessStatus.Active)))
            {
                throw new UnauthorizedAccessException("Account access is unavailable.");
            }
            var permissions = employee.Role.RolePermissions
                .Select(rp => rp.Permission.Name)
                .ToList();

            var (newAccessToken, expiresAt) = _jwtTokenGenerator.GenerateAccessToken(employee, permissions);
            var newRefreshToken = _jwtTokenGenerator.GenerateRefreshToken();

            var newRefreshTokenEntity = new RefreshToken
            {
                Token = newRefreshToken,
                ExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays),
                EmployeeId = employee.Id,
                CreatedByIp = ipAddress,
                RestaurantId = employee.RestaurantId
            };

            await _context.RefreshTokens.AddAsync(newRefreshTokenEntity, cancellationToken);
            await _context.SaveChangesAsync(cancellationToken);

            return new LoginResponse(
                newAccessToken,
                newRefreshToken,
                expiresAt,
                new UserDto(employee.Id, employee.Username, employee.Email, employee.Role.Name),
                employee.Restaurant != null ? new TenantDto(employee.Restaurant.Id, employee.Restaurant.Name) : null,
                permissions
            );
        }

        public async Task RevokeTokenAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken = default)
        {
            var dbRefreshToken = await _context.RefreshTokens
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(rt => rt.Token == refreshToken, cancellationToken);

            if (dbRefreshToken == null)
            {
                throw new DomainException("Invalid refresh token.");
            }

            if (dbRefreshToken.IsRevoked)
            {
                return; // Already revoked, ignore
            }

            dbRefreshToken.IsRevoked = true;
            dbRefreshToken.RevokedByIp = ipAddress;
            dbRefreshToken.LastModifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<MeResponse> GetCurrentUserAsync(CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.Id.HasValue)
            {
                throw new UnauthorizedAccessException("User is not authenticated.");
            }

            var employee = await _context.Employees
                .IgnoreQueryFilters()
                .Include(e => e.Role)
                    .ThenInclude(r => r.RolePermissions)
                        .ThenInclude(rp => rp.Permission)
                .Include(e => e.Restaurant)
                .FirstOrDefaultAsync(e => e.Id == _currentUser.Id.Value, cancellationToken);

            if (employee == null)
            {
                throw new KeyNotFoundException("Authenticated user not found.");
            }

            var permissions = employee.Role.RolePermissions
                .Select(rp => rp.Permission.Name)
                .OrderBy(p => p)
                .ToList();

            var enabledModules = employee.RestaurantId.HasValue && _entitlementService != null
                ? await _entitlementService.GetEnabledModulesAsync(employee.RestaurantId.Value, cancellationToken)
                : AppModules.All;

            return new MeResponse(
                UserId: employee.Id,
                Name: employee.Username,
                Email: employee.Email,
                RestaurantId: employee.RestaurantId,
                RestaurantName: employee.Restaurant?.Name,
                Role: employee.Role.Name,
                Permissions: permissions,
                EnabledModules: employee.Role.Name == "SupportAgent" ? new[] { "Support" } : enabledModules
            );
        }
    }
}
