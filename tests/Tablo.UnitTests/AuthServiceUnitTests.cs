using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RefreshToken;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.Common.Settings;
using Tablo.Application.Services;
using Tablo.Domain.Entities;
using Tablo.Domain.Exceptions;
using Tablo.Infrastructure.Persistence;
using Tablo.Infrastructure.Security;
using Tablo.Infrastructure.Services;
using Xunit;

namespace Tablo.UnitTests
{
    // ---------------------------------------------------------------
    // Test fakes — minimal implementations to avoid PostgreSQL in unit tests
    // ---------------------------------------------------------------

    /// <summary>
    /// Test double for ICurrentTenant that has no tenant set by default.
    /// Call Set(id) to simulate an authenticated tenant context.
    /// </summary>
    public class FakeCurrentTenant : ICurrentTenant
    {
        private Guid? _id;

        public Guid? Id => _id;
        public bool IsTenantSet => _id.HasValue;

        public void Set(Guid? id) => _id = id;
    }

    /// <summary>
    /// Test double for ICurrentUser that has no user set by default.
    /// Call Set(...) to simulate an authenticated HTTP context user.
    /// </summary>
    public class FakeCurrentUser : ICurrentUser
    {
        private Guid? _id;
        private string? _username;
        private string? _email;
        private string? _role;
        private List<string> _permissions = new();

        public Guid? Id => _id;
        public string? Username => _username;
        public string? Email => _email;
        public string? Role => _role;
        public IReadOnlyList<string> Permissions => _permissions;
        public bool IsAuthenticated => _id.HasValue;

        public void Set(Guid id, string username, string email, string role)
        {
            _id = id;
            _username = username;
            _email = email;
            _role = role;
        }
    }

    // ---------------------------------------------------------------
    // Shared test fixture: wires up in-memory DbContext + real services
    // ---------------------------------------------------------------

    public class AuthServiceTestBase : IDisposable
    {
        protected readonly ApplicationDbContext DbContext;
        protected readonly FakeCurrentTenant FakeTenant;
        protected readonly FakeCurrentUser FakeUser;
        protected readonly PasswordHasher Hasher;
        protected readonly JwtTokenGenerator JwtGenerator;
        protected readonly JwtSettings JwtSettings;

        protected AuthServiceTestBase()
        {
            FakeTenant = new FakeCurrentTenant();
            FakeUser = new FakeCurrentUser();

            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString()) // Unique DB per test class
                .ConfigureWarnings(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
                .Options;

            DbContext = new ApplicationDbContext(options, FakeTenant, new FakeEncryptionService());

            JwtSettings = new JwtSettings
            {
                Secret = "UnitTestSecretKey_MustBe32CharsOrMore_ForHmacSha256",
                Issuer = "TabluTest",
                Audience = "TabluTestUsers",
                AccessTokenExpirationMinutes = 15,
                RefreshTokenExpirationDays = 7
            };

            Hasher = new PasswordHasher();
            JwtGenerator = new JwtTokenGenerator(Options.Create(JwtSettings));
        }

        protected AuthService CreateAuthService() =>
            new AuthService(
                DbContext,
                Hasher,
                JwtGenerator,
                Options.Create(JwtSettings),
                FakeUser);

        /// <summary>
        /// Seeds a restaurant + system roles + permissions and returns an employee
        /// registered as the given role name (default: RestaurantOwner).
        /// </summary>
        protected async Task<(Employee employee, Restaurant restaurant, Role role)> SeedEmployeeAsync(
            string roleName = "RestaurantOwner",
            string? password = "SecurePassword123!",
            bool isActive = true)
        {
            // Seed permissions
            var permissionNames = new[]
            {
                "order.view", "order.accept", "order.prepare", "order.ready", "order.serve",
                "menu.view", "menu.create", "menu.update", "menu.delete",
                "table.view", "table.create", "table.update", "table.delete",
                "employee.view", "employee.create", "employee.update", "employee.delete",
                "reports.view", "settings.manage"
            };

            var permissions = permissionNames.Select(n => new Permission { Name = n }).ToList();
            DbContext.Permissions.AddRange(permissions);

            // Seed role
            var role = new Role { Name = roleName, RestaurantId = null };
            DbContext.Roles.Add(role);

            // Link all permissions to this role
            foreach (var perm in permissions)
            {
                DbContext.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionId = perm.Id });
            }

            // Create restaurant
            var restaurant = new Restaurant { Name = "Test Restaurant" };
            DbContext.Restaurants.Add(restaurant);

            // Create employee
            var employee = new Employee
            {
                Username = $"testuser_{Guid.NewGuid().ToString()[..6]}",
                Email = $"test_{Guid.NewGuid().ToString()[..6]}@tablu.com",
                PasswordHash = Hasher.HashPassword(password!),
                IsActive = isActive,
                RestaurantId = restaurant.Id,
                RoleId = role.Id
            };
            DbContext.Employees.Add(employee);

            await DbContext.SaveChangesAsync();
            return (employee, restaurant, role);
        }

        public void Dispose()
        {
            DbContext.Dispose();
        }
    }

    // ---------------------------------------------------------------
    // Auth Service Unit Tests
    // ---------------------------------------------------------------

    public class AuthServiceLoginTests : AuthServiceTestBase
    {
        [Fact]
        public async Task Login_ShouldSucceed_WithValidCredentials()
        {
            // Arrange
            var password = "ValidPassword123!";
            var (employee, restaurant, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            // Act
            var result = await svc.LoginAsync(new LoginRequest(employee.Email, password), ipAddress: null);

            // Assert
            result.Should().NotBeNull();
            result.AccessToken.Should().NotBeNullOrWhiteSpace();
            result.RefreshToken.Should().NotBeNullOrWhiteSpace();
            result.User.Should().NotBeNull();
            result.User.Email.Should().Be(employee.Email);
            result.User.Role.Should().Be("RestaurantOwner");
            result.Tenant.Should().NotBeNull();
            result.Tenant!.Id.Should().Be(restaurant.Id);
            result.Permissions.Should().NotBeEmpty();
        }

        [Fact]
        public async Task Login_ShouldFail_WithNonExistentEmail()
        {
            // Arrange
            await SeedEmployeeAsync();
            var svc = CreateAuthService();

            // Act
            var act = async () => await svc.LoginAsync(
                new LoginRequest("nobody@example.com", "anyPassword"), ipAddress: null);

            // Assert — must not reveal whether email or password is wrong
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Invalid email or password.");
        }

        [Fact]
        public async Task Login_ShouldFail_WithWrongPassword()
        {
            // Arrange
            var (employee, _, _) = await SeedEmployeeAsync(password: "CorrectPassword123!");
            var svc = CreateAuthService();

            // Act
            var act = async () => await svc.LoginAsync(
                new LoginRequest(employee.Email, "WrongPassword456!"), ipAddress: null);

            // Assert — same error as missing email (prevents enumeration)
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Invalid email or password.");
        }

        [Fact]
        public async Task Login_ShouldFail_WhenUserIsInactive()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password, isActive: false);
            var svc = CreateAuthService();

            // Act
            var act = async () => await svc.LoginAsync(
                new LoginRequest(employee.Email, password), ipAddress: null);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("User account is inactive.");
        }

        [Fact]
        public async Task Login_ShouldGenerateValidAccessToken()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            // Act
            var result = await svc.LoginAsync(new LoginRequest(employee.Email, password), ipAddress: null);

            // Assert — token is non-empty and has correct JWT structure
            result.AccessToken.Should().NotBeNullOrWhiteSpace();
            result.AccessToken.Split('.').Should().HaveCount(3); // header.payload.signature
            result.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
        }

        [Fact]
        public async Task Login_ShouldPersistRefreshToken_InDatabase()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            // Act
            var result = await svc.LoginAsync(new LoginRequest(employee.Email, password), ipAddress: "127.0.0.1");

            // Assert — refresh token exists in the DB
            var storedToken = DbContext.RefreshTokens
                .FirstOrDefault(rt => rt.Token == result.RefreshToken);
            storedToken.Should().NotBeNull();
            storedToken!.EmployeeId.Should().Be(employee.Id);
            storedToken.IsRevoked.Should().BeFalse();
            storedToken.ExpiryTime.Should().BeAfter(DateTime.UtcNow);
            storedToken.CreatedByIp.Should().Be("127.0.0.1");
        }

        [Fact]
        public async Task Login_ShouldNotReturnPasswordHash_InResponse()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            // Act
            var result = await svc.LoginAsync(new LoginRequest(employee.Email, password), ipAddress: null);

            // Assert — serialize response and check no password hash leaks
            var json = System.Text.Json.JsonSerializer.Serialize(result);
            json.Should().NotContain(employee.PasswordHash.Substring(0, 10)); // partial match test
        }

        [Fact]
        public async Task Login_ShouldIncludePermissions_InResponse()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            // Act
            var result = await svc.LoginAsync(new LoginRequest(employee.Email, password), ipAddress: null);

            // Assert
            result.Permissions.Should().NotBeEmpty();
            result.Permissions.Should().Contain("employee.view");
            result.Permissions.Should().Contain("menu.view");
        }
    }

    public class AuthServiceRefreshTests : AuthServiceTestBase
    {
        [Fact]
        public async Task RefreshToken_ShouldSucceed_WithValidTokenPair()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();
            var loginResult = await svc.LoginAsync(new LoginRequest(employee.Email, password), null);

            // Act
            var refreshResult = await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginResult.AccessToken, loginResult.RefreshToken), null);

            // Assert
            refreshResult.Should().NotBeNull();
            refreshResult.AccessToken.Should().NotBeNullOrWhiteSpace();
            refreshResult.RefreshToken.Should().NotBeNullOrWhiteSpace();
            refreshResult.RefreshToken.Should().NotBe(loginResult.RefreshToken); // rotated
        }

        [Fact]
        public async Task RefreshToken_ShouldRevokeOldToken_AfterRotation()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();
            var loginResult = await svc.LoginAsync(new LoginRequest(employee.Email, password), null);
            var oldRefreshToken = loginResult.RefreshToken;

            // Act — rotate
            await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginResult.AccessToken, oldRefreshToken), null);

            // Assert — old token is now revoked in DB
            var oldStored = DbContext.RefreshTokens
                .FirstOrDefault(rt => rt.Token == oldRefreshToken);
            oldStored.Should().NotBeNull();
            oldStored!.IsRevoked.Should().BeTrue();
        }

        [Fact]
        public async Task RefreshToken_ShouldFail_WhenTokenIsRevoked()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();
            var loginResult = await svc.LoginAsync(new LoginRequest(employee.Email, password), null);

            // Rotate once (revokes original)
            await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginResult.AccessToken, loginResult.RefreshToken), null);

            // Act — try to use revoked token again
            var act = async () => await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginResult.AccessToken, loginResult.RefreshToken), null);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Revoked refresh token.");
        }

        [Fact]
        public async Task RefreshToken_ShouldFail_WithInvalidRefreshToken()
        {
            // Arrange
            var password = "Password123!";
            var (employee, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();
            var loginResult = await svc.LoginAsync(new LoginRequest(employee.Email, password), null);

            // Act
            var act = async () => await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginResult.AccessToken, "this-is-not-a-valid-refresh-token"), null);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Invalid refresh token.");
        }

        [Fact]
        public async Task RefreshToken_ShouldFail_WhenAccessTokenBelongsToDifferentUser()
        {
            // Arrange — two users
            var password = "Password123!";
            var (employeeA, _, _) = await SeedEmployeeAsync(password: password);
            var (employeeB, _, _) = await SeedEmployeeAsync(password: password);
            var svc = CreateAuthService();

            var loginA = await svc.LoginAsync(new LoginRequest(employeeA.Email, password), null);
            var loginB = await svc.LoginAsync(new LoginRequest(employeeB.Email, password), null);

            // Act — use A's access token with B's refresh token (token mismatch)
            var act = async () => await svc.RefreshTokenAsync(
                new RefreshTokenRequest(loginA.AccessToken, loginB.RefreshToken), null);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Token mismatch.");
        }
    }

    public class AuthServiceMeTests : AuthServiceTestBase
    {
        [Fact]
        public async Task GetCurrentUser_ShouldReturnUserInfo_WhenAuthenticated()
        {
            // Arrange
            var password = "Password123!";
            var (employee, restaurant, role) = await SeedEmployeeAsync(password: password);

            // Simulate authenticated context
            FakeUser.Set(employee.Id, employee.Username, employee.Email, role.Name);

            var svc = CreateAuthService();

            // Act
            var result = await svc.GetCurrentUserAsync();

            // Assert
            result.Should().NotBeNull();
            result.UserId.Should().Be(employee.Id);
            result.Name.Should().Be(employee.Username);
            result.Email.Should().Be(employee.Email);
            result.RestaurantId.Should().Be(restaurant.Id);
            result.RestaurantName.Should().Be(restaurant.Name);
            result.Role.Should().Be(role.Name);
            result.Permissions.Should().NotBeEmpty();
        }

        [Fact]
        public async Task GetCurrentUser_ShouldThrow_WhenNotAuthenticated()
        {
            // Arrange — FakeUser has no user set (not authenticated)
            var svc = CreateAuthService();

            // Act
            var act = async () => await svc.GetCurrentUserAsync();

            // Assert
            await act.Should().ThrowAsync<UnauthorizedAccessException>()
                .WithMessage("User is not authenticated.");
        }

        [Fact]
        public async Task GetCurrentUser_ShouldNotExposePasswordHash()
        {
            // Arrange
            var password = "Password123!";
            var (employee, restaurant, role) = await SeedEmployeeAsync(password: password);
            FakeUser.Set(employee.Id, employee.Username, employee.Email, role.Name);
            var svc = CreateAuthService();

            // Act
            var result = await svc.GetCurrentUserAsync();

            // Assert — serialized response must not contain any part of the password hash
            var json = System.Text.Json.JsonSerializer.Serialize(result);
            json.Should().NotContain("PasswordHash");
            json.Should().NotContain("passwordHash");
        }
    }

    public class AuthServiceRegisterOwnerTests : AuthServiceTestBase
    {
        [Fact]
        public async Task RegisterOwner_ShouldCreateRestaurantAndEmployee()
        {
            // Arrange — seed the RestaurantOwner system role first
            var ownerRole = new Role { Name = "RestaurantOwner", RestaurantId = null };
            DbContext.Roles.Add(ownerRole);
            await DbContext.SaveChangesAsync();

            var svc = CreateAuthService();
            var request = new RegisterOwnerRequest(
                RestaurantName: "My Test Restaurant",
                Username: "owner_test",
                Email: "owner@example.com",
                Password: "SecurePassword123!");

            // Act
            var result = await svc.RegisterOwnerAsync(request);

            // Assert
            result.Should().NotBeNull();
            result.AccessToken.Should().NotBeNullOrWhiteSpace();
            result.RefreshToken.Should().NotBeNullOrWhiteSpace();
            result.User.Username.Should().Be("owner_test");
            result.User.Email.Should().Be("owner@example.com");
            result.Tenant.Should().NotBeNull();
            result.Tenant!.Name.Should().Be("My Test Restaurant");
        }

        [Fact]
        public async Task RegisterOwner_ShouldFail_WhenEmailAlreadyTaken()
        {
            // Arrange — seed owner role + existing employee with same email
            var (existingEmployee, _, _) = await SeedEmployeeAsync();
            var ownerRole = DbContext.Roles.First(r => r.Name == "RestaurantOwner");
            var svc = CreateAuthService();

            var request = new RegisterOwnerRequest(
                RestaurantName: "Another Restaurant",
                Username: "brand_new_user",
                Email: existingEmployee.Email, // conflict!
                Password: "Password123!");

            // Act
            var act = async () => await svc.RegisterOwnerAsync(request);

            // Assert
            await act.Should().ThrowAsync<DomainException>()
                .WithMessage("Username or Email is already taken.");
        }
    }

    public class FakeEncryptionService : IEncryptionService
    {
        public string? Encrypt(string? plainText) => plainText;
        public string? Decrypt(string? cipherText) => cipherText;
    }
}
