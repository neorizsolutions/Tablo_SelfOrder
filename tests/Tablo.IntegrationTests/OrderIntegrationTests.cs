using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Restaurants;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class OrderIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public OrderIntegrationTests(TabloWebApplicationFactory factory)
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
            return apiResult!.Data!;
        }

        [Fact]
        public async Task PlaceOrder_ShouldSucceedAndPersistPriceSnapshot_WhenValid()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // 1. Setup Restaurant Settings
            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 10.00m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 5.00m
            );
            await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);

            // 2. Setup Category
            var createCatReq = new CreateMenuCategoryRequest(Name: "Main Course");
            var catRes = await authClient.PostAsJsonAsync("/api/v1/menu/categories", createCatReq);
            var category = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;

            // 3. Setup Menu Item (Butter Chicken, ₹200)
            var createItemReq = new CreateMenuItemRequest(
                MenuCategoryId: category.Id,
                Name: "Butter Chicken",
                Description: "Delicious curry",
                Price: 200.00m,
                Image: null
            );
            var itemRes = await authClient.PostAsJsonAsync("/api/v1/menu/items", createItemReq);
            var menuItem = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // 4. Place Order (Quantity = 2) - TableId is null
            var createOrderReq = new CreateOrderRequest(
                TableId: null,
                Items: new[] { new CreateOrderItemRequest(menuItem.Id, 2) }
            );
            var orderRes = await authClient.PostAsJsonAsync("/api/v1/orders", createOrderReq);
            orderRes.StatusCode.Should().Be(HttpStatusCode.OK);

            var order = (await orderRes.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;

            // Financial Calculations Check:
            // Subtotal: 200 * 2 = 400
            // Tax: 10% of 400 = 40
            // Service Charge: 5% of 400 = 20
            // Total: 400 + 40 + 20 = 460
            order.Subtotal.Should().Be(400.00m);
            order.Tax.Should().Be(40.00m);
            order.ServiceCharge.Should().Be(20.00m);
            order.Total.Should().Be(460.00m);
            order.Status.Should().Be("PENDINGPAYMENT");

            // 5. Test pricing snapshot persistence when Menu Item price and Tax rates change
            // Update Menu Item price to ₹250
            var updateItemReq = new UpdateMenuItemRequest(
                MenuCategoryId: category.Id,
                Name: "Butter Chicken",
                Description: "Delicious curry",
                Price: 250.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1
            );
            await authClient.PutAsJsonAsync($"/api/v1/menu/items/{menuItem.Id}", updateItemReq);

            // Update tax rates to 15% and service charges to 8%
            var updateSettingsReq2 = updateSettingsReq with { TaxRate = 15.00m, ServiceChargeRate = 8.00m };
            await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq2);

            // Verify existing order prices are unchanged
            var checkOrderRes = await authClient.GetAsync($"/api/v1/orders/{order.Id}");
            var checkOrder = (await checkOrderRes.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;
            checkOrder.Subtotal.Should().Be(400.00m);
            checkOrder.Tax.Should().Be(40.00m);
            checkOrder.ServiceCharge.Should().Be(20.00m);
            checkOrder.Total.Should().Be(460.00m);
        }

        [Fact]
        public async Task Orders_ShouldEnforceStrictTenantIsolationAndCrossTenantBoundaries()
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

            // Tenant A Setup Menu Item
            var catResA = await clientA.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters A"));
            var categoryA = (await catResA.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemResA = await clientA.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(categoryA.Id, "Item A", null, 100m, null));
            var menuItemA = (await itemResA.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // Tenant B Setup Menu Item
            var catResB = await clientB.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters B"));
            var categoryB = (await catResB.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemResB = await clientB.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(categoryB.Id, "Item B", null, 150m, null));
            var menuItemB = (await itemResB.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // 1. Mixed-Tenant Menu Item Attack:
            // Tenant A owner attempts to order Tenant B item -> rejected
            var mixedItemOrder = new CreateOrderRequest(null, new[] { new CreateOrderItemRequest(menuItemB.Id, 1) });
            (await clientA.PostAsJsonAsync("/api/v1/orders", mixedItemOrder)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 2. Mixed items (A + B) Attack -> rejected
            var mixedItemsOrder = new CreateOrderRequest(null, new[] { new CreateOrderItemRequest(menuItemA.Id, 1), new CreateOrderItemRequest(menuItemB.Id, 1) });
            (await clientA.PostAsJsonAsync("/api/v1/orders", mixedItemsOrder)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 3. Secure isolation check:
            // Tenant A creates valid Order A
            var validReq = new CreateOrderRequest(null, new[] { new CreateOrderItemRequest(menuItemA.Id, 1) });
            var resA = await clientA.PostAsJsonAsync("/api/v1/orders", validReq);
            var orderA = (await resA.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;

            // Tenant B attempts to fetch Order A -> Not Found
            (await clientB.GetAsync($"/api/v1/orders/{orderA.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Tenant B attempts to accept/manipulate Order A -> Not Found
            (await clientB.PostAsync($"/api/v1/orders/{orderA.Id}/accept", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
