using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Tablu.Api;
using Tablu.Api.Common;
using Tablu.Application.Auth.Commands.Login;
using Tablu.Application.Auth.Commands.RefreshToken;
using Tablu.Application.Auth.Commands.RegisterOwner;
using Tablu.Application.Auth.Queries.GetCurrentUser;
using Tablu.Application.Employees.Commands.CreateEmployee;
using Tablu.Application.Employees.Queries.GetEmployee;
using Xunit;

namespace Tablu.IntegrationTests
{
    public class AuthAndTenancyIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public AuthAndTenancyIntegrationTests(WebApplicationFactory<Program> factory)
        {
            _factory = factory;
        }

        private async Task<LoginResponse> OnboardOwnerAsync(HttpClient client, string suffix)
        {
            var request = new RegisterOwnerRequest(
                RestaurantName: $"Restaurant_{suffix}",
                Username: $"owner_{suffix}",
                Email: $"owner_{suffix}@tablu.com",
                Password: "SecurePassword123!"
            );

            var response = await client.PostAsJsonAsync("/api/v1/auth/register-owner", request);
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            return apiResult.Data!;
        }

        [Fact]
        public async Task RegisterOwnerAndLogin_ShouldSucceed_WithValidCredentials()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardData = await OnboardOwnerAsync(client, suffix);

            var loginRequest = new LoginRequest(
                Email: onboardData.User.Email,
                Password: "SecurePassword123!"
            );

            // Act
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

            // Assert
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            
            var data = apiResult.Data!;
            data.AccessToken.Should().NotBeNullOrWhiteSpace();
            data.RefreshToken.Should().NotBeNullOrWhiteSpace();
            data.User.Email.Should().Be(loginRequest.Email);
            data.User.Role.Should().Be("RestaurantOwner");
            data.Tenant.Should().NotBeNull();
            data.Tenant!.Name.Should().Be($"Restaurant_{suffix}");
            data.Permissions.Should().Contain("employee.view");
        }

        [Fact]
        public async Task Login_ShouldFail_WithInvalidCredentials()
        {
            // Arrange
            var client = _factory.CreateClient();
            var loginRequest = new LoginRequest(
                Email: "nonexistent_user_email@tablu.com",
                Password: "WrongPassword!"
            );

            // Act
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);

            // Assert
            loginResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<object>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeFalse();
            apiResult.Message.Should().Contain("Invalid email or password");
        }

        [Fact]
        public async Task RefreshTokenRotation_ShouldWorkAndThenFail_WhenOldTokenIsUsed()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardData = await OnboardOwnerAsync(client, suffix);

            var refreshRequest = new RefreshTokenRequest(
                AccessToken: onboardData.AccessToken,
                RefreshToken: onboardData.RefreshToken
            );

            // Act - First rotation (should succeed)
            var refreshResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);
            
            // Assert
            refreshResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await refreshResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();

            var newTokens = apiResult.Data!;
            newTokens.AccessToken.Should().NotBeNullOrWhiteSpace();
            newTokens.RefreshToken.Should().NotBeNullOrWhiteSpace();
            newTokens.RefreshToken.Should().NotBe(onboardData.RefreshToken);

            // Act - Second rotation using the revoked old refresh token (should fail)
            var invalidRefreshResponse = await client.PostAsJsonAsync("/api/v1/auth/refresh", refreshRequest);

            // Assert
            invalidRefreshResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var errorResult = await invalidRefreshResponse.Content.ReadFromJsonAsync<ApiResponse<object>>();
            errorResult.Should().NotBeNull();
            errorResult!.Succeeded.Should().BeFalse();
            errorResult.Message.Should().Contain("Revoked refresh token");
        }

        [Fact]
        public async Task AccessEmployeeEndpoint_ShouldBeDenied_WhenUnauthenticatedOrNoPermissions()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act - Unauthenticated call
            var unauthResponse = await client.GetAsync("/api/v1/employees");

            // Assert
            unauthResponse.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task TenantIsolationBoundary_ShouldBeStrictlyEnforced()
        {
            // Arrange
            var client = _factory.CreateClient();
            
            // 1. Onboard Tenant A and Tenant B
            var tenantASuffix = Guid.NewGuid().ToString().Substring(0, 8);
            var tenantBSuffix = Guid.NewGuid().ToString().Substring(0, 8);

            var tenantAAuth = await OnboardOwnerAsync(client, tenantASuffix);
            var tenantBAuth = await OnboardOwnerAsync(client, tenantBSuffix);

            var clientA = _factory.CreateClient();
            clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tenantAAuth.AccessToken);

            var clientB = _factory.CreateClient();
            clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tenantBAuth.AccessToken);

            // 2. Query Tenant A employees as Tenant A -> should see only 1 employee (Owner A)
            var employeesAResponse = await clientA.GetAsync("/api/v1/employees");
            employeesAResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var employeesAResult = await employeesAResponse.Content.ReadFromJsonAsync<ApiResponse<List<EmployeeDto>>>();
            employeesAResult!.Succeeded.Should().BeTrue();
            employeesAResult.Data.Should().HaveCount(1);
            employeesAResult.Data!.First().Username.Should().Be(tenantAAuth.User.Username);
            employeesAResult.Data!.First().RestaurantId.Should().Be(tenantAAuth.Tenant!.Id);

            // 3. Query Tenant B employees as Tenant B -> should see only 1 employee (Owner B)
            var employeesBResponse = await clientB.GetAsync("/api/v1/employees");
            employeesBResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var employeesBResult = await employeesBResponse.Content.ReadFromJsonAsync<ApiResponse<List<EmployeeDto>>>();
            employeesBResult!.Succeeded.Should().BeTrue();
            employeesBResult.Data.Should().HaveCount(1);
            employeesBResult.Data!.First().Username.Should().Be(tenantBAuth.User.Username);
            employeesBResult.Data!.First().RestaurantId.Should().Be(tenantBAuth.Tenant!.Id);

            // 4. Create a new Employee in Tenant A
            var createEmployeeRequest = new CreateEmployeeRequest(
                Username: $"waiter_{tenantASuffix}",
                Email: $"waiter_{tenantASuffix}@tablu.com",
                Password: "SecurePassword123!",
                RoleName: "Waiter"
            );

            var createResponse = await clientA.PostAsJsonAsync("/api/v1/employees", createEmployeeRequest);
            createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<EmployeeDto>>();
            createResult!.Succeeded.Should().BeTrue();
            var newEmployeeId = createResult.Data!.Id;

            // 5. Query Tenant A employees as Tenant A again -> should now see 2 employees (Owner A + Waiter)
            var employeesAResponse2 = await clientA.GetAsync("/api/v1/employees");
            var employeesAResult2 = await employeesAResponse2.Content.ReadFromJsonAsync<ApiResponse<List<EmployeeDto>>>();
            employeesAResult2!.Data.Should().HaveCount(2);

            // 6. Query Tenant B employees as Tenant B again -> should still see only 1 employee (Owner B)
            var employeesBResponse2 = await clientB.GetAsync("/api/v1/employees");
            var employeesBResult2 = await employeesBResponse2.Content.ReadFromJsonAsync<ApiResponse<List<EmployeeDto>>>();
            employeesBResult2!.Data.Should().HaveCount(1);
            employeesBResult2.Data!.Any(e => e.Id == newEmployeeId).Should().BeFalse();

            // 7. Try to fetch the Tenant A employee details using Tenant B's token -> should return 404 Not Found (enforced by EF query filters!)
            var fetchResponse = await clientB.GetAsync($"/api/v1/employees/{newEmployeeId}");
            fetchResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        // ---------------------------------------------------------------
        // GET /api/v1/auth/me — endpoint tests
        // ---------------------------------------------------------------

        [Fact]
        public async Task AuthMe_ShouldReturn401_WhenUnauthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act — no Authorization header
            var response = await client.GetAsync("/api/v1/auth/me");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task AuthMe_ShouldReturnCurrentUserInfo_WhenAuthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardData = await OnboardOwnerAsync(client, suffix);

            var authenticatedClient = _factory.CreateClient();
            authenticatedClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", onboardData.AccessToken);

            // Act
            var response = await authenticatedClient.GetAsync("/api/v1/auth/me");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<MeResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();

            var data = apiResult.Data!;
            data.UserId.Should().Be(onboardData.User.Id);
            data.Email.Should().Be(onboardData.User.Email);
            data.Name.Should().Be(onboardData.User.Username);
            data.Role.Should().Be("RestaurantOwner");
            data.RestaurantId.Should().Be(onboardData.Tenant!.Id);
            data.RestaurantName.Should().Be($"Restaurant_{suffix}");
            data.Permissions.Should().NotBeEmpty();
            data.Permissions.Should().Contain("employee.view");
        }

        [Fact]
        public async Task AuthMe_ShouldNotContainSensitiveData()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardData = await OnboardOwnerAsync(client, suffix);

            var authenticatedClient = _factory.CreateClient();
            authenticatedClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", onboardData.AccessToken);

            // Act
            var response = await authenticatedClient.GetAsync("/api/v1/auth/me");
            var body = await response.Content.ReadAsStringAsync();

            // Assert — response body must not contain any hint of sensitive fields
            body.Should().NotContainAny("PasswordHash", "passwordHash", "password_hash");
            body.Should().NotContainAny("RefreshToken", "refreshToken", "refresh_token");
        }

        [Fact]
        public async Task AuthMe_ShouldReturn401_WhenTokenIsExpiredOrMalformed()
        {
            // Arrange
            var client = _factory.CreateClient();
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", "this.is.a.malformed.jwt.token");

            // Act
            var response = await client.GetAsync("/api/v1/auth/me");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        // ---------------------------------------------------------------
        // Permission-based authorization tests
        // ---------------------------------------------------------------

        [Fact]
        public async Task ProtectedEndpoint_ShouldReturn403_WhenPermissionIsMissing()
        {
            // Arrange — register a Waiter (limited permissions)
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var ownerAuth = await OnboardOwnerAsync(client, suffix);

            var ownerClient = _factory.CreateClient();
            ownerClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", ownerAuth.AccessToken);

            // Create a waiter employee under owner's restaurant
            var waiterRequest = new CreateEmployeeRequest(
                Username: $"waiter_{suffix}",
                Email: $"waiter_{suffix}@tablu.com",
                Password: "SecurePassword123!",
                RoleName: "Waiter"
            );
            var createResp = await ownerClient.PostAsJsonAsync("/api/v1/employees", waiterRequest);
            createResp.StatusCode.Should().Be(HttpStatusCode.OK);

            // Login as the waiter
            var waiterLogin = await client.PostAsJsonAsync("/api/v1/auth/login",
                new LoginRequest($"waiter_{suffix}@tablu.com", "SecurePassword123!"));
            var waiterAuth = (await waiterLogin.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            // Waiter does NOT have employee.create permission
            waiterAuth.Permissions.Should().NotContain("employee.create");

            var waiterClient = _factory.CreateClient();
            waiterClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", waiterAuth.AccessToken);

            // Act — waiter tries to create an employee (requires employee.create)
            var anotherEmployeeRequest = new CreateEmployeeRequest(
                Username: $"staff_{suffix}",
                Email: $"staff_{suffix}@tablu.com",
                Password: "SecurePassword123!",
                RoleName: "Waiter"
            );
            var response = await waiterClient.PostAsJsonAsync("/api/v1/employees", anotherEmployeeRequest);

            // Assert — 403 Forbidden (authenticated but lacking permission)
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }
}
