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
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Restaurants;
using Tablo.Domain.Entities;
using Tablo.Infrastructure.Persistence;
using Tablo.Application.Common.Interfaces;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class RestaurantAndSettingsIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public RestaurantAndSettingsIntegrationTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task<LoginResponse> OnboardOwnerAsync(HttpClient client, string suffix)
        {
            var request = new RegisterOwnerRequest(
                RestaurantName: $"Restro_{suffix}",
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
        public async Task RestaurantProfile_GetAndUpdate_ShouldSucceed()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authorizedClient = _factory.CreateClient();
            authorizedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // Act - Get Profile
            var getResponse = await authorizedClient.GetAsync("/api/v1/restaurants/me");
            
            // Assert
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var getResult = await getResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantResponse>>();
            getResult!.Succeeded.Should().BeTrue();
            getResult.Data!.Name.Should().Be($"Restro_{suffix}");
            getResult.Data.Address.Should().BeNull();

            // Act - Update Profile
            var updateRequest = new UpdateRestaurantRequest(
                Name: $"Updated_Restro_{suffix}",
                Address: "123 Food Street",
                Phone: "+19876543210",
                Logo: "https://images.tablu.com/logo.png"
            );
            var updateResponse = await authorizedClient.PutAsJsonAsync("/api/v1/restaurants/me", updateRequest);

            // Assert
            updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantResponse>>();
            updateResult!.Succeeded.Should().BeTrue();
            updateResult.Data!.Name.Should().Be(updateRequest.Name);
            updateResult.Data.Address.Should().Be(updateRequest.Address);
            updateResult.Data.Phone.Should().Be(updateRequest.Phone);
            updateResult.Data.Logo.Should().Be(updateRequest.Logo);
        }

        [Fact]
        public async Task RestaurantSettings_GetAndUpdate_ShouldSucceed()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authorizedClient = _factory.CreateClient();
            authorizedClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // Act - Get default Settings (provisioned automatically)
            var getResponse = await authorizedClient.GetAsync("/api/v1/settings");

            // Assert
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var getResult = await getResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>();
            getResult!.Succeeded.Should().BeTrue();
            getResult.Data!.Currency.Should().Be("INR");
            getResult.Data.Timezone.Should().Be("UTC");
            getResult.Data.OrderingEnabled.Should().BeTrue();
            getResult.Data.TaxEnabled.Should().BeFalse();

            // Act - Update Settings
            var updateRequest = new UpdateRestaurantSettingsRequest(
                Currency: "USD",
                Timezone: "EST",
                OrderingEnabled: false,
                TaxEnabled: true,
                TaxRate: 8.25m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 10.00m
            );
            var updateResponse = await authorizedClient.PutAsJsonAsync("/api/v1/settings", updateRequest);

            // Assert
            updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>();
            updateResult!.Succeeded.Should().BeTrue();
            updateResult.Data!.Currency.Should().Be(updateRequest.Currency);
            updateResult.Data.Timezone.Should().Be(updateRequest.Timezone);
            updateResult.Data.OrderingEnabled.Should().Be(updateRequest.OrderingEnabled);
            updateResult.Data.TaxEnabled.Should().Be(updateRequest.TaxEnabled);
            updateResult.Data.TaxRate.Should().Be(updateRequest.TaxRate);
            updateResult.Data.ServiceChargeEnabled.Should().Be(updateRequest.ServiceChargeEnabled);
            updateResult.Data.ServiceChargeRate.Should().Be(updateRequest.ServiceChargeRate);
        }

        [Fact]
        public async Task SettingsEndpoints_ShouldReturnUnauthorized_WhenRequestIsUnauthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act & Assert
            (await client.GetAsync("/api/v1/restaurants/me")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.PutAsJsonAsync("/api/v1/restaurants/me", new UpdateRestaurantRequest("Name", null, null, null))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.GetAsync("/api/v1/settings")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.PutAsJsonAsync("/api/v1/settings", new UpdateRestaurantSettingsRequest("USD", "UTC", true, false, 0, false, 0))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task SettingsEndpoints_ShouldReturnForbidden_WhenUserLacksSettingsManagePermission()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            string waiterEmail = $"waiter_{suffix}@tablu.com";
            string waiterPassword = "SecurePassword123!";

            // Seed waiter employee Directly
            using (var scope = _factory.Services.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

                var restaurant = context.Restaurants.First(r => r.Id == auth.Tenant!.Id);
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

            // Login as Waiter
            var loginRequest = new LoginRequest(waiterEmail, waiterPassword);
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            loginResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var waiterAuth = (await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            var waiterClient = _factory.CreateClient();
            waiterClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", waiterAuth.AccessToken);

            // Act & Assert - Waiter attempts to fetch settings or update settings -> Forbidden
            (await waiterClient.GetAsync("/api/v1/settings")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await waiterClient.PutAsJsonAsync("/api/v1/settings", new UpdateRestaurantSettingsRequest("USD", "UTC", true, false, 0, false, 0))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await waiterClient.GetAsync("/api/v1/restaurants/me")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task SettingsAndProfile_ShouldMaintainStrictTenantIsolation()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffixA = Guid.NewGuid().ToString().Substring(0, 8);
            var suffixB = Guid.NewGuid().ToString().Substring(0, 8);

            var authA = await OnboardOwnerAsync(client, suffixA);
            var authB = await OnboardOwnerAsync(client, suffixB);

            var clientA = _factory.CreateClient();
            clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authA.AccessToken);

            var clientB = _factory.CreateClient();
            clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authB.AccessToken);

            // 1. Update Restaurant A settings to USD and Restaurant B settings to EUR
            var updateA = new UpdateRestaurantSettingsRequest("USD", "EST", true, true, 5.0m, false, 0);
            (await clientA.PutAsJsonAsync("/api/v1/settings", updateA)).StatusCode.Should().Be(HttpStatusCode.OK);

            var updateB = new UpdateRestaurantSettingsRequest("EUR", "CET", false, true, 10.0m, true, 8.0m);
            (await clientB.PutAsJsonAsync("/api/v1/settings", updateB)).StatusCode.Should().Be(HttpStatusCode.OK);

            // 2. Fetch settings as A -> must return USD (A settings)
            var resA = await clientA.GetAsync("/api/v1/settings");
            var settingsA = (await resA.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;
            settingsA.Currency.Should().Be("USD");
            settingsA.Timezone.Should().Be("EST");

            // 3. Fetch settings as B -> must return EUR (B settings)
            var resB = await clientB.GetAsync("/api/v1/settings");
            var settingsB = (await resB.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;
            settingsB.Currency.Should().Be("EUR");
            settingsB.Timezone.Should().Be("CET");
        }
    }
}
