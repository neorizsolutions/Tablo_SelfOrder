using System;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Payments;
using Tablo.Application.Restaurants;
using Tablo.Api.Controllers.v1;
using Xunit;

namespace Tablo.IntegrationTests.Orders
{
    public class ProcessBillTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public ProcessBillTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task ProcessBill_ShouldSucceed_AndRejectDuplicates()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardReq = new RegisterOwnerRequest(
                RestaurantName: $"Restro_{suffix}",
                Username: $"owner_{suffix}",
                Email: $"owner_{suffix}@tablu.com",
                Password: "SecurePassword123!"
            );
            var onboardResponse = await client.PostAsJsonAsync("/api/v1/auth/register-owner", onboardReq);
            onboardResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var owner = (await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);

            // Configure settings
            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 10.00m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 5.00m
            );
            await staffClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var dbSettings = await db.RestaurantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.RestaurantId == owner.Tenant.Id);
                if (dbSettings != null)
                {
                    dbSettings.PaymentWebhookSecret = "whsec_test_secret";
                    dbSettings.PaymentApiSecret = "sk_test_123";
                    await db.SaveChangesAsync();
                }
            }

            // Create Menu
            var cat = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Main Dishes"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var menuItem = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(cat.Id, "Burger", "Juicy", 150.00m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            var settingsResponse = await staffClient.GetAsync("/api/v1/settings");
            var settings = (await settingsResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            // Checkout
            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settings.QrToken,
                Items: new[] { new CreateOrderItemRequest(menuItem.Id, 1) },
                IdempotencyToken: Guid.NewGuid().ToString()
            );
            var checkoutRes = await client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            checkoutRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var publicOrder = (await checkoutRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            Guid orderGuid;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var dbOrder = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrder.PublicOrderToken);
                orderGuid = dbOrder!.Id;
            }

            // Pay
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderGuid, "Stripe"));
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;

            var verifyReq = new VerifyPaymentRequest(
                OrderId: orderGuid,
                RazorpayOrderId: intent.TransactionId,
                RazorpayPaymentId: "pay_test_123456",
                RazorpaySignature: "test_signature_ok"
            );
            var verifyRes = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            verifyRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // PROCESS BILL (First time should succeed)
            var processRes1 = await staffClient.PostAsync($"/api/v1/orders/barcode/{publicOrder.PublicOrderToken}/process", null);
            processRes1.StatusCode.Should().Be(HttpStatusCode.OK);
            var processedOrder = (await processRes1.Content.ReadFromJsonAsync<ApiResponse<OrderResponse>>())!.Data!;
            processedOrder.BillProcessed.Should().BeTrue();
            processedOrder.BillProcessedAtUtc.Should().NotBeNull();

            // PROCESS BILL (Duplicate should fail with 409 Conflict)
            var processRes2 = await staffClient.PostAsync($"/api/v1/orders/barcode/{publicOrder.PublicOrderToken}/process", null);
            processRes2.StatusCode.Should().Be(HttpStatusCode.Conflict);

            var errorResponse = await processRes2.Content.ReadFromJsonAsync<ApiResponse<object>>();
            errorResponse!.Message.Should().Contain("Bill already processed");
        }
        
        [Fact]
        public async Task ProcessBill_UnpaidOrder_ShouldReturnBadRequest()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardReq = new RegisterOwnerRequest(
                RestaurantName: $"Restro_{suffix}",
                Username: $"owner_{suffix}",
                Email: $"owner_{suffix}@tablu.com",
                Password: "SecurePassword123!"
            );
            var onboardResponse = await client.PostAsJsonAsync("/api/v1/auth/register-owner", onboardReq);
            var owner = (await onboardResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", owner.AccessToken);

            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 10.00m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 5.00m
            );
            await staffClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);

            var cat = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Main Dishes"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var menuItem = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(cat.Id, "Burger", "Juicy", 150.00m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            var settingsResponse = await staffClient.GetAsync("/api/v1/settings");
            var settings = (await settingsResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settings.QrToken,
                Items: new[] { new CreateOrderItemRequest(menuItem.Id, 1) },
                IdempotencyToken: Guid.NewGuid().ToString()
            );
            var checkoutRes = await client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            var publicOrder = (await checkoutRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            // Process directly without paying
            var processRes = await staffClient.PostAsync($"/api/v1/orders/barcode/{publicOrder.PublicOrderToken}/process", null);
            processRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
            var errorResponse = await processRes.Content.ReadFromJsonAsync<ApiResponse<object>>();
            errorResponse!.Message.Should().Contain("Order cannot be treated as paid");
        }

        [Fact]
        public async Task ProcessBill_CrossTenant_ShouldBeRejected()
        {
            // Arrange - Create Restaurant A
            var clientA = _factory.CreateClient();
            var suffixA = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardReqA = new RegisterOwnerRequest($"Restro_{suffixA}", $"owner_{suffixA}", $"owner_{suffixA}@tablu.com", "SecurePassword123!");
            var ownerA = (await (await clientA.PostAsJsonAsync("/api/v1/auth/register-owner", onboardReqA)).Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
            var staffClientA = _factory.CreateClient();
            staffClientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerA.AccessToken);

            // Configure settings and menu for Restaurant A
            var updateSettingsReq = new UpdateRestaurantSettingsRequest("INR", "UTC", true, true, 10.00m, true, 5.00m);
            await staffClientA.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var dbSettings = await db.RestaurantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.RestaurantId == ownerA.Tenant.Id);
                if (dbSettings != null) { dbSettings.PaymentWebhookSecret = "whsec_test_secret"; dbSettings.PaymentApiSecret = "sk_test_123"; await db.SaveChangesAsync(); }
            }
            var cat = (await (await staffClientA.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Main Dishes"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var menuItem = (await (await staffClientA.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(cat.Id, "Burger", "Juicy", 150.00m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;
            var settings = (await (await staffClientA.GetAsync("/api/v1/settings")).Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            // Create Order A
            var checkoutRes = await clientA.PostAsJsonAsync("/api/v1/public/orders", new CreatePublicOrderRequest(settings.QrToken, new[] { new CreateOrderItemRequest(menuItem.Id, 1) }, Guid.NewGuid().ToString()));
            var publicOrder = (await checkoutRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            Guid orderGuid;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                orderGuid = (await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrder.PublicOrderToken))!.Id;
            }

            // Pay Order A
            var intent = (await (await clientA.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderGuid, "Stripe"))).Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;
            await clientA.PostAsJsonAsync("/api/v1/public/payments/verify", new VerifyPaymentRequest(orderGuid, intent.TransactionId, "pay_test_123", "sig"));

            // Arrange - Create Restaurant B
            var clientB = _factory.CreateClient();
            var suffixB = Guid.NewGuid().ToString().Substring(0, 8);
            var onboardReqB = new RegisterOwnerRequest($"Restro_{suffixB}", $"owner_{suffixB}", $"owner_{suffixB}@tablu.com", "SecurePassword123!");
            var ownerB = (await (await clientB.PostAsJsonAsync("/api/v1/auth/register-owner", onboardReqB)).Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;
            var staffClientB = _factory.CreateClient();
            staffClientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerB.AccessToken);

            // Act - Lookup by Restaurant B
            var lookupRes = await staffClientB.GetAsync($"/api/v1/orders/barcode/{publicOrder.PublicOrderToken}");
            lookupRes.StatusCode.Should().Be(HttpStatusCode.Forbidden); // ExceptionHandlingMiddleware maps UnauthorizedAccessException to 403 Forbidden

            // Act - Process by Restaurant B
            var processRes = await staffClientB.PostAsync($"/api/v1/orders/barcode/{publicOrder.PublicOrderToken}/process", null);
            processRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // Assert - Order A unchanged
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var order = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.Id == orderGuid);
                order!.BillProcessed.Should().BeFalse();
                order.BillProcessedAtUtc.Should().BeNull();
            }
        }
    }
}
