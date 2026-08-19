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
    public class CustomerOrderingIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public CustomerOrderingIntegrationTests(WebApplicationFactory<Program> factory)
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
        public async Task CustomerPublicFlows_ShouldSucceedAndEnforceSecurityBoundaries()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffixA = Guid.NewGuid().ToString().Substring(0, 8);
            var suffixB = Guid.NewGuid().ToString().Substring(0, 8);

            var ownerA = await OnboardOwnerAsync(client, suffixA);
            var ownerB = await OnboardOwnerAsync(client, suffixB);

            var clientA = _factory.CreateClient();
            clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);

            var clientB = _factory.CreateClient();
            clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerB.AccessToken);

            // Restaurant A setups settings, category, items, table
            var updateSettingsReq = new UpdateRestaurantSettingsRequest("INR", "UTC", true, true, 10m, false, 0m);
            await clientA.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);

            var catA = (await (await clientA.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Drinks"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemA = (await (await clientA.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(catA.Id, "Lime Juice", null, 50m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            var tableA = (await (await clientA.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("T-A"))).Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // Restaurant B setups category and item
            var catB = (await (await clientB.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Sides"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemB = (await (await clientB.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(catB.Id, "Fries", null, 80m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // 1. Resolve QR token checks
            // Valid QR token
            var getMenuRes = await client.GetAsync($"/api/v1/public/menu/{tableA.QrToken}");
            getMenuRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var menuResponse = (await getMenuRes.Content.ReadFromJsonAsync<ApiResponse<PublicMenuResponse>>())!.Data!;
            menuResponse.RestaurantName.Should().Be($"Restro_{suffixA}");
            menuResponse.TableNumber.Should().Be("T-A");

            // Invalid QR token -> returns 404
            var getMenuInvalidRes = await client.GetAsync("/api/v1/public/menu/invalid_token");
            getMenuInvalidRes.StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 2. Ordering Enabled check
            // Disable ordering on Restaurant A
            await clientA.PutAsJsonAsync("/api/v1/settings", updateSettingsReq with { OrderingEnabled = false });
            (await client.GetAsync($"/api/v1/public/menu/{tableA.QrToken}")).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Re-enable ordering
            await clientA.PutAsJsonAsync("/api/v1/settings", updateSettingsReq with { OrderingEnabled = true });

            // 3. Place Public Order (Quantity = 2)
            var createOrderReq = new CreatePublicOrderRequest(
                QrToken: tableA.QrToken,
                Items: new[] { new CreateOrderItemRequest(itemA.Id, 2) }
            );
            var orderRes = await client.PostAsJsonAsync("/api/v1/public/orders", createOrderReq);
            orderRes.StatusCode.Should().Be(HttpStatusCode.OK);

            var publicOrder = (await orderRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;
            publicOrder.OrderNumber.Should().NotBeNullOrEmpty();
            publicOrder.Subtotal.Should().Be(100m); // 50 * 2
            publicOrder.Tax.Should().Be(10m);       // 10%
            publicOrder.Total.Should().Be(110m);
            publicOrder.Status.Should().Be("PLACED");

            // 4. Retrieve Public Order Status using token
            var getPublicOrderRes = await client.GetAsync($"/api/v1/public/orders/{publicOrder.PublicOrderToken}");
            getPublicOrderRes.StatusCode.Should().Be(HttpStatusCode.OK);
            (await getPublicOrderRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!.Status.Should().Be("PLACED");

            // Guessing/scanning another guest's token -> fails
            (await client.GetAsync("/api/v1/public/orders/random_fake_token")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 5. Price Change Scenario:
            // Customer starts checkout when price is ₹50. Price updates to ₹60. Order placed.
            // Update item price
            await clientA.PutAsJsonAsync($"/api/v1/menu/items/{itemA.Id}", new UpdateMenuItemRequest(catA.Id, "Lime Juice", null, 60m, null, true, true, 0));
            // Place order -> price must be ₹60 (Subtotal = 120, Tax = 12, Total = 132)
            var orderRes2 = await client.PostAsJsonAsync("/api/v1/public/orders", createOrderReq);
            var publicOrder2 = (await orderRes2.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;
            publicOrder2.Subtotal.Should().Be(120m);
            publicOrder2.Total.Should().Be(132m);

            // 6. Tenant Attack Test:
            // Customer scans Restaurant A QR, but tries to order Restaurant B item -> rejected
            var mixedReq = new CreatePublicOrderRequest(
                QrToken: tableA.QrToken,
                Items: new[] { new CreateOrderItemRequest(itemB.Id, 1) }
            );
            (await client.PostAsJsonAsync("/api/v1/public/orders", mixedReq)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 7. Mid-session Security Test:
            // Deactivate Table
            await clientA.PostAsync($"/api/v1/tables/{tableA.Id}/deactivate", null);
            // Attempt order -> rejected
            (await client.PostAsJsonAsync("/api/v1/public/orders", createOrderReq)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Re-activate table
            await clientA.PostAsync($"/api/v1/tables/{tableA.Id}/activate", null);
            (await client.PostAsJsonAsync("/api/v1/public/orders", createOrderReq)).StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
