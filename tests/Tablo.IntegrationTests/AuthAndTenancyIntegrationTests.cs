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
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RefreshToken;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Auth.Queries.GetCurrentUser;
using Tablo.Application.Menu;
using Tablo.Domain.Entities;
using Tablo.Infrastructure.Persistence;
using Tablo.Application.Common.Interfaces;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class AuthAndTenancyIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public AuthAndTenancyIntegrationTests(TabloWebApplicationFactory factory)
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
        public async Task AccessMenuEndpoint_ShouldBeDenied_WhenUnauthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act - Unauthenticated call
            var unauthResponse = await client.GetAsync("/api/v1/menu/categories");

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

            // 2. Create a Category in Tenant A
            var createCategoryRequest = new CreateMenuCategoryRequest(Name: $"Beverages_{tenantASuffix}", Description: "Cold Drinks");
            var createResponse = await clientA.PostAsJsonAsync("/api/v1/menu/categories", createCategoryRequest);
            createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>();
            createResult!.Succeeded.Should().BeTrue();
            var newCategoryId = createResult.Data!.Id;

            // 3. Query Tenant A categories as Tenant A -> should see it
            var categoriesAResponse = await clientA.GetAsync("/api/v1/menu/categories");
            categoriesAResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var categoriesAResult = await categoriesAResponse.Content.ReadFromJsonAsync<ApiResponse<List<MenuCategoryResponse>>>();
            categoriesAResult!.Data.Should().Contain(c => c.Id == newCategoryId);

            // 4. Query Tenant B categories as Tenant B -> should NOT see it (isolation check)
            var categoriesBResponse = await clientB.GetAsync("/api/v1/menu/categories");
            categoriesBResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var categoriesBResult = await categoriesBResponse.Content.ReadFromJsonAsync<ApiResponse<List<MenuCategoryResponse>>>();
            categoriesBResult!.Data.Should().NotContain(c => c.Id == newCategoryId);

            // 5. Try to fetch Tenant A category details using Tenant B's token -> should return 404 Not Found
            var fetchResponse = await clientB.GetAsync($"/api/v1/menu/categories/{newCategoryId}");
            fetchResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task GetCurrentUser_ShouldSucceed_WhenAuthenticated()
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

            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<UserDto>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();

            var user = apiResult.Data!;
            user.Email.Should().Be(onboardData.User.Email);
            user.Role.Should().Be("RestaurantOwner");
        }

        [Fact]
        public async Task ProtectedEndpoint_ShouldReturn403_WhenPermissionIsMissing()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var ownerAuth = await OnboardOwnerAsync(client, suffix);

            // Seed a Waiter user directly in the database
            string waiterEmail = $"waiter_{suffix}@tablu.com";
            string waiterPassword = "SecurePassword123!";

            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

                var restaurant = context.Restaurants.First(r => r.Id == ownerAuth.Tenant!.Id);
                var waiterRole = context.Roles.First(r => r.RestaurantId == null && r.Name == "Waiter");

                var employee = new Employee
                {
                    RestaurantId = restaurant.Id,
                    Username = $"waiter_{suffix}",
                    Email = waiterEmail,
                    PasswordHash = hasher.HashPassword(waiterPassword),
                    RoleId = waiterRole.Id,
                    IsActive = true
                };

                await context.Employees.AddAsync(employee);
                await context.SaveChangesAsync();
            }

            // Login as the waiter
            var waiterLogin = await client.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest(waiterEmail, waiterPassword));
            waiterLogin.StatusCode.Should().Be(HttpStatusCode.OK);
            var waiterAuth = (await waiterLogin.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            // Waiter does NOT have menu.create permission
            waiterAuth.Permissions.Should().NotContain("menu.create");

            var waiterClient = _factory.CreateClient();
            waiterClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", waiterAuth.AccessToken);

            // Act — waiter tries to create a menu category (requires menu.create)
            var response = await waiterClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Hacked Category"));

            // Assert — 403 Forbidden (authenticated but lacking permission)
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }
}
