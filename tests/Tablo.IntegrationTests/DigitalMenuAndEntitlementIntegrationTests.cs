using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Common.Interfaces;
using Tablo.Application.DigitalMenu;
using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Payments;
using Tablo.Application.PlatformAdmin;
using Tablo.Application.Restaurants;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class DigitalMenuAndEntitlementIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public DigitalMenuAndEntitlementIntegrationTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task<string> GetPlatformAdminTokenAsync(HttpClient client)
        {
            var loginRequest = new LoginRequest("admin@tablo.com", "Admin123!");
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            return apiResult!.Data!.AccessToken;
        }

        private async Task<(HttpClient Client, string QrToken, Guid RestaurantId)> CreateRestaurantWithModulesAsync(
            string suffix,
            List<string> modules)
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var createReq = new CreatePlatformRestaurantRequest(
                RestaurantName: $"EntitlementRestro_{suffix}",
                OwnerUsername: $"owner_{suffix}",
                OwnerEmail: $"owner_{suffix}@tablo.com",
                OwnerPassword: "SecurePassword123!",
                EnabledModules: modules
            );

            var createRes = await adminClient.PostAsJsonAsync("/api/v1/platformadmin/restaurants", createReq);
            createRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var restData = (await createRes.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>())!.Data!;

            // Login as owner to get client
            var publicClient = _factory.CreateClient();
            var loginRes = await publicClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"owner_{suffix}@tablo.com", "SecurePassword123!"));
            loginRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var ownerToken = (await loginRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!.AccessToken;

            var ownerClient = _factory.CreateClient();
            ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerToken);

            // Get QrToken from settings
            var settingsRes = await ownerClient.GetAsync("/api/v1/settings");
            settingsRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var settings = (await settingsRes.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            return (ownerClient, settings.QrToken!, restData.Id);
        }

        [Fact]
        public async Task DigitalMenuOnlyRestaurant_CanBrowseDigitalMenu_ButIsBlockedFromOrderingFlow()
        {
            // Arrange: Provision restaurant with only DigitalMenu enabled
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var (ownerClient, qrToken, _) = await CreateRestaurantWithModulesAsync(suffix, new List<string> { AppModules.DigitalMenu });
            var publicClient = _factory.CreateClient();

            // Owner adds category and item
            var catRes = await ownerClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Appetizers", "Starters"));
            catRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            var itemRes = await ownerClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(catId, "Garlic Bruschetta", "Toasted baguette", 180m, null));
            itemRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            // Act 1: Public Digital Menu endpoint returns 200 OK with catalog
            var digitalMenuRes = await publicClient.GetAsync($"/api/v1/public/digital-menu/{qrToken}");
            digitalMenuRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var menuData = (await digitalMenuRes.Content.ReadFromJsonAsync<ApiResponse<PublicDigitalMenuResponse>>())!.Data!;
            menuData.RestaurantName.Should().Be($"EntitlementRestro_{suffix}");
            menuData.Categories.Should().ContainSingle(c => c.Name == "Appetizers");
            menuData.Categories.First().Items.Should().ContainSingle(i => i.Name == "Garlic Bruschetta");

            // Act 2: Online ordering menu endpoint returns 403 Forbidden
            var orderingMenuRes = await publicClient.GetAsync($"/api/v1/public/menu/{qrToken}");
            orderingMenuRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // Act 3: Public order creation endpoint returns 403 Forbidden
            var createOrderReq = new CreatePublicOrderRequest(
                QrToken: qrToken,
                Items: new[] { new CreateOrderItemRequest(itemId, 1) }
            );
            var orderRes = await publicClient.PostAsJsonAsync("/api/v1/public/orders", createOrderReq);
            orderRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task PaymentSafety_CreateIntentResolvesRequestBodyAndBlocks_WhenOnlineOrderingDisabled()
        {
            // Arrange: Setup an order under a restaurant with all modules enabled
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var (ownerClient, qrToken, restaurantId) = await CreateRestaurantWithModulesAsync(suffix, AppModules.All.ToList());
            var publicClient = _factory.CreateClient();

            var catRes = await ownerClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Mains"));
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;
            var itemRes = await ownerClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(catId, "Risotto", null, 300m, null));
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            var orderRes = await publicClient.PostAsJsonAsync("/api/v1/public/orders", new CreatePublicOrderRequest(qrToken, new[] { new CreateOrderItemRequest(itemId, 1) }));
            orderRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var order = (await orderRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            // Now admin disables OnlineOrdering for this restaurant
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var updateRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}", new UpdatePlatformRestaurantRequest(
                Name: $"EntitlementRestro_{suffix}",
                Address: null,
                Phone: null,
                Logo: null,
                IsActive: true,
                EnabledModules: new List<string> { AppModules.DigitalMenu } // OnlineOrdering removed
            ));
            updateRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Act 1: Attempting to create a payment intent for this order must be blocked with 403 Forbidden
            var intentReq = new { orderId = order.OrderId!.Value, gateway = "Razorpay" };
            var intentRes = await publicClient.PostAsJsonAsync("/api/v1/public/payments/intent", intentReq);
            intentRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // Act 2: Verify endpoint must NOT be blocked by 403 module check for previously initiated payments
            var verifyReq = new VerifyPaymentRequest(
                OrderId: order.OrderId!.Value,
                RazorpayOrderId: "order_fake123",
                RazorpayPaymentId: "pay_fake123",
                RazorpaySignature: "sig_fake123"
            );
            var verifyRes = await publicClient.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            // Verify will fail signature or key check with 400 Bad Request, NOT 403 Forbidden!
            // This proves module gating does not block verification reconciliation.
            verifyRes.StatusCode.Should().NotBe(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Scanner_DependencyEnforcement_BlocksScannerWhenOnlineOrderingIsDisabled()
        {
            // Arrange: Provision restaurant with only CollectionScanner enabled (without OnlineOrdering)
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var (ownerClient, _, _) = await CreateRestaurantWithModulesAsync(suffix, new List<string> { AppModules.CollectionScanner });

            // Act: Attempt to access barcode scanner endpoint
            var scannerRes = await ownerClient.GetAsync("/api/v1/orders/barcode/nonexistent_token");

            // Assert: Must be rejected with 403 Forbidden because CollectionScanner requires OnlineOrdering
            scannerRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task LegacyRestaurant_WithNoModuleRecords_RetainsFullAccess_WhileModernDeletedRecordsAreDenied()
        {
            var publicClient = _factory.CreateClient();
            var legacyToken = "legacy_qr_" + Guid.NewGuid().ToString().Substring(0, 8);
            var modernToken = "modern_qr_" + Guid.NewGuid().ToString().Substring(0, 8);

            using (var scope = _factory.Services.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // 1. Legacy restaurant created BEFORE cutoff with 0 records in RestaurantModules
                var legacyRestaurant = new Restaurant
                {
                    Name = "Legacy Bistro",
                    QrToken = legacyToken,
                    IsActive = true,
                    AccessStatus = AccessStatus.Active,
                    CreatedUtc = AppModules.LegacyCutoffUtc.AddDays(-10) // Prior to cutoff
                };

                var legacySettings = new RestaurantSettings
                {
                    RestaurantId = legacyRestaurant.Id,
                    OrderingEnabled = true,
                    Currency = "INR"
                };

                // 2. Modern restaurant created AFTER cutoff with 0 records in RestaurantModules (e.g. records deleted)
                var modernRestaurant = new Restaurant
                {
                    Name = "Modern Bistro",
                    QrToken = modernToken,
                    IsActive = true,
                    AccessStatus = AccessStatus.Active,
                    CreatedUtc = AppModules.LegacyCutoffUtc.AddDays(5) // After cutoff
                };

                var modernSettings = new RestaurantSettings
                {
                    RestaurantId = modernRestaurant.Id,
                    OrderingEnabled = true,
                    Currency = "INR"
                };

                await dbContext.Restaurants.AddRangeAsync(legacyRestaurant, modernRestaurant);
                await dbContext.RestaurantSettings.AddRangeAsync(legacySettings, modernSettings);
                await dbContext.SaveChangesAsync();
            }

            // Act 1: Legacy restaurant accesses public menu -> 200 OK
            var legacyRes = await publicClient.GetAsync($"/api/v1/public/menu/{legacyToken}");
            legacyRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Act 2: Modern restaurant with missing records accesses public menu -> 403 Forbidden (deleting records denies access)
            var modernRes = await publicClient.GetAsync($"/api/v1/public/menu/{modernToken}");
            modernRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
    }
}
