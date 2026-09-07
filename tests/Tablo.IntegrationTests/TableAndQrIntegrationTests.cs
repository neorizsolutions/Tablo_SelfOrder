using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Restaurants;
using Tablo.Application.Tables;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class TableAndQrIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public TableAndQrIntegrationTests(TabloWebApplicationFactory factory)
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
        public async Task PublicCommonQrResolution_ShouldWorkCorrectly()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // Fetch settings to obtain the restaurant's Common QR Token
            var settingsResponse = await authClient.GetAsync("/api/v1/settings");
            settingsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var settingsResult = await settingsResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>();
            settingsResult!.Succeeded.Should().BeTrue();
            var qrToken = settingsResult.Data!.QrToken;
            qrToken.Should().NotBeNullOrEmpty();

            // 1. Resolve Valid Common QR -> Success
            var resolveResponse = await client.GetAsync($"/api/v1/public/qr/{qrToken}");
            resolveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var resolveResult = await resolveResponse.Content.ReadFromJsonAsync<ApiResponse<QrResolutionResponse>>();
            resolveResult!.Succeeded.Should().BeTrue();
            resolveResult.Data!.RestaurantName.Should().Be($"Restro_{suffix}");
            resolveResult.Data.TableNumber.Should().BeNull(); // Common QR has no table assignment
            resolveResult.Data.IsOrderingEnabled.Should().BeTrue();

            // 2. Disable ordering in settings -> Resolve should block (BadRequest)
            var updateSettingsRequest = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: false,
                TaxEnabled: false,
                TaxRate: 0,
                ServiceChargeEnabled: false,
                ServiceChargeRate: 0
            );
            var updateSettingsResponse = await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsRequest);
            updateSettingsResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var resolveDisabledResponse = await client.GetAsync($"/api/v1/public/qr/{qrToken}");
            resolveDisabledResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 3. Re-enable ordering in settings -> Resolve should pass again
            updateSettingsRequest = updateSettingsRequest with { OrderingEnabled = true };
            await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsRequest);

            var resolveEnabledResponse = await client.GetAsync($"/api/v1/public/qr/{qrToken}");
            resolveEnabledResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
