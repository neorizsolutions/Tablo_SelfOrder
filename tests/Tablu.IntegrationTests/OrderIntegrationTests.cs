using System;
using System.Collections.Generic;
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
using Tablu.Application.Auth.Commands.RegisterOwner;
using Tablu.Application.Menu;
using Tablu.Application.Orders;
using Tablu.Application.Restaurants;
using Tablu.Application.Tables;
using Xunit;

namespace Tablu.IntegrationTests
{
    public class OrderIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public OrderIntegrationTests(WebApplicationFactory<Program> factory)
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
        public async Task OrderFlowAndPricingSnapshots_ShouldBeAuthoritativeAndSecure()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // 1. Setup Restaurant Settings (Enable Tax = 10% and Service Charge = 5%)
            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 10.00m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 5.00m
            );
            var settingsRes = await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);
            settingsRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 2. Setup Category
            var createCatReq = new CreateMenuCategoryRequest(Name: "Main Dishes");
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

            // 4. Setup Table
            var createTableReq = new CreateTableRequest(TableNumber: "T1");
            var tableRes = await authClient.PostAsJsonAsync("/api/v1/tables", createTableReq);
            var table = (await tableRes.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // 5. Place Order (Quantity = 2)
            var createOrderReq = new CreateOrderRequest(
                TableId: table.Id,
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
            order.Status.Should().Be("PLACED");

            // 6. Test pricing snapshot persistence when Menu Item price and Tax rates change
            // Update Menu Item price to ₹250
            var updateItemReq = new UpdateMenuItemRequest(
                MenuCategoryId: category.Id,
                Name: "Butter Chicken",
                Description: "Delicious curry",
                Price: 250.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 0
            );
            await authClient.PutAsJsonAsync($"/api/v1/menu/items/{menuItem.Id}", updateItemReq);

            // Update tax rate to 18%
            await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq with { TaxRate = 18.00m });

            // Fetch old order and assert financials are unchanged
            var getOrderRes = await authClient.GetAsync($"/api/v1/orders/{order.Id}");
            var fetchedOrder = (await getOrderRes.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;

            fetchedOrder.Subtotal.Should().Be(400.00m);
            fetchedOrder.Tax.Should().Be(40.00m);
            fetchedOrder.ServiceCharge.Should().Be(20.00m);
            fetchedOrder.Total.Should().Be(460.00m);

            // 7. Test state machine transitions
            // Transition: PLACED -> ACCEPTED
            var acceptRes = await authClient.PostAsync($"/api/v1/orders/{order.Id}/accept", null);
            acceptRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Transition: ACCEPTED -> PREPARING
            var prepRes = await authClient.PostAsync($"/api/v1/orders/{order.Id}/prepare", null);
            prepRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Transition: PREPARING -> READY
            var readyRes = await authClient.PostAsync($"/api/v1/orders/{order.Id}/ready", null);
            readyRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Transition: READY -> SERVED
            var serveRes = await authClient.PostAsync($"/api/v1/orders/{order.Id}/serve", null);
            serveRes.StatusCode.Should().Be(HttpStatusCode.OK);
            (await serveRes.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!.Status.Should().Be("SERVED");

            // Attempting to transition terminal order to cancelled -> must fail
            var cancelRes = await authClient.PostAsync($"/api/v1/orders/{order.Id}/cancel", null);
            cancelRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task MixedTenantAndIsolation_ShouldBeStrictlyRejected()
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

            // Tenant A Setup Table & Menu Item
            var catResA = await clientA.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters A"));
            var categoryA = (await catResA.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemResA = await clientA.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(categoryA.Id, "Item A", null, 100m, null));
            var menuItemA = (await itemResA.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            var tableResA = await clientA.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("TA"));
            var tableA = (await tableResA.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // Tenant B Setup Table & Menu Item
            var catResB = await clientB.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters B"));
            var categoryB = (await catResB.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemResB = await clientB.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(categoryB.Id, "Item B", null, 150m, null));
            var menuItemB = (await itemResB.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            var tableResB = await clientB.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("TB"));
            var tableB = (await tableResB.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // 1. Mixed-Tenant Table Attack:
            // Tenant A owner attempts to place order on Tenant B table -> rejected
            var mixedTableOrder = new CreateOrderRequest(tableB.Id, new[] { new CreateOrderItemRequest(menuItemA.Id, 1) });
            (await clientA.PostAsJsonAsync("/api/v1/orders", mixedTableOrder)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 2. Mixed-Tenant Menu Item Attack:
            // Tenant A owner attempts to order Tenant B item on Tenant A table -> rejected
            var mixedItemOrder = new CreateOrderRequest(tableA.Id, new[] { new CreateOrderItemRequest(menuItemB.Id, 1) });
            (await clientA.PostAsJsonAsync("/api/v1/orders", mixedItemOrder)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 3. Mixed items (A + B) Attack -> rejected
            var mixedItemsOrder = new CreateOrderRequest(tableA.Id, new[] { new CreateOrderItemRequest(menuItemA.Id, 1), new CreateOrderItemRequest(menuItemB.Id, 1) });
            (await clientA.PostAsJsonAsync("/api/v1/orders", mixedItemsOrder)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 4. Secure isolation check:
            // Tenant A creates valid Order A
            var validReq = new CreateOrderRequest(tableA.Id, new[] { new CreateOrderItemRequest(menuItemA.Id, 1) });
            var resA = await clientA.PostAsJsonAsync("/api/v1/orders", validReq);
            var orderA = (await resA.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;

            // Tenant B attempts to fetch Order A -> Not Found
            (await clientB.GetAsync($"/api/v1/orders/{orderA.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Tenant B attempts to accept/manipulate Order A -> Not Found
            (await clientB.PostAsync($"/api/v1/orders/{orderA.Id}/accept", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
