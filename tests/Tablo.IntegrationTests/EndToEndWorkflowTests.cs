using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tablo.Api.Common;
using Tablo.Api.Controllers.v1;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;

using Tablo.Application.Menu;
using Tablo.Application.Orders;
using Tablo.Application.Payments;
using Tablo.Application.Restaurants;
using Tablo.Application.Tables;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class EndToEndWorkflowTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public EndToEndWorkflowTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private string ComputeSignature(string payload, string secret)
        {
            using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
            {
                var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
                return Convert.ToHexString(hash).ToLower();
            }
        }

        [Fact]
        public async Task FullSelfServiceLifecycle_ShouldWorkAtomicAndSecure()
        {
            // STEP 1: Admin register-owner onboard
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

            // STEP 2: Configure settings (taxes, payment secrets)
            var webhookSecret = "whsec_test_secret";
            var updateSettingsReq = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: true,
                TaxEnabled: true,
                TaxRate: 10.00m,
                ServiceChargeEnabled: true,
                ServiceChargeRate: 5.00m
            );
            var settingsResponse = await staffClient.PutAsJsonAsync("/api/v1/settings", updateSettingsReq);
            settingsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var settingsResult = (await settingsResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var dbSettings = await db.RestaurantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.RestaurantId == owner.Tenant.Id);
                if (dbSettings != null)
                {
                    dbSettings.PaymentWebhookSecret = webhookSecret;
                    dbSettings.PaymentApiSecret = "sk_test_123";
                    await db.SaveChangesAsync();
                }
            }

            // Create Menu Category & Item
            var cat = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Main Dishes"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var menuItem = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(cat.Id, "Butter Chicken", "Rich curry", 200.00m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // STEP 3: Resolve Common QR
            var getMenuRes = await client.GetAsync($"/api/v1/public/menu/{settingsResult.QrToken}");
            getMenuRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var menu = (await getMenuRes.Content.ReadFromJsonAsync<ApiResponse<PublicMenuResponse>>())!.Data!;
            menu.RestaurantName.Should().Be($"Restro_{suffix}");

            // STEP 4: Customer checks out
            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settingsResult.QrToken,
                Items: new[] { new CreateOrderItemRequest(menuItem.Id, 2) },
                IdempotencyToken: Guid.NewGuid().ToString()
            );
            var checkoutRes = await client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            checkoutRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var publicOrder = (await checkoutRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;
            publicOrder.Total.Should().Be(460.00m);
            publicOrder.Status.Should().Be("PENDINGPAYMENT");

            // Verify order exists in DB but payment is Pending
            var checkOrderPaidRes = await client.GetAsync($"/api/v1/public/orders/{publicOrder.PublicOrderToken}");
            var checkOrder = (await checkOrderPaidRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            Guid orderGuid;
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var dbOrder = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrder.PublicOrderToken);
                orderGuid = dbOrder!.Id;
            }

            // STEP 5: Create Payment Intent (Razorpay Order on backend)
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderGuid, "Stripe"));
            intentRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;
            intent.TransactionId.Should().NotBeNullOrEmpty();

            // STEP 6: Verify Payment (simulates Razorpay checkout callback → server verification)
            // The test mock provider always returns true for VerifyPaymentSignatureAsync.
            var verifyReq = new VerifyPaymentRequest(
                OrderId: orderGuid,
                RazorpayOrderId: intent.TransactionId,      // Razorpay Order ID from intent
                RazorpayPaymentId: "pay_test_123456",       // Simulated Razorpay Payment ID
                RazorpaySignature: "test_signature_ok"      // Accepted by mock provider
            );
            var verifyRes = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            verifyRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var verifyData = (await verifyRes.Content.ReadFromJsonAsync<ApiResponse<VerifyPaymentResponse>>())!.Data!;
            verifyData.IsVerified.Should().BeTrue();
            verifyData.PublicOrderToken.Should().Be(publicOrder.PublicOrderToken);

            // STEP 7: Verify order transitioned to Paid status
            var checkPaidRes = await client.GetAsync($"/api/v1/public/orders/{publicOrder.PublicOrderToken}");
            var paidOrder = (await checkPaidRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;
            paidOrder.Status.Should().Be("PAID");

            // STEP 8: Idempotency — calling /verify again with same payment should return already-paid result
            var verifyAgainRes = await client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);
            verifyAgainRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var verifyAgainData = (await verifyAgainRes.Content.ReadFromJsonAsync<ApiResponse<VerifyPaymentResponse>>())!.Data!;
            verifyAgainData.IsVerified.Should().BeTrue(); // Idempotent — returns success
        }

        [Fact]
        public async Task CheckoutIdempotency_ConcurrentRequests_ShouldSucceedAndReturnSameOrder()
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

            // Create Menu Category & Item
            var cat = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Sides"))).Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var menuItem = (await (await staffClient.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(cat.Id, "French Fries", null, 100.00m, null))).Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            // Fetch Settings QrToken
            var settingsResponse = await staffClient.GetAsync("/api/v1/settings");
            var settings = (await settingsResponse.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            // Set up checkout payload with a unique IdempotencyToken
            var idempotencyToken = Guid.NewGuid().ToString();
            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settings.QrToken,
                Items: new[] { new CreateOrderItemRequest(menuItem.Id, 1) },
                IdempotencyToken: idempotencyToken
            );

            // Act - Start two simultaneous checkout requests
            var task1 = client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            var task2 = client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);

            var responses = await Task.WhenAll(task1, task2);

            // Assert
            responses[0].StatusCode.Should().Be(HttpStatusCode.OK);
            responses[1].StatusCode.Should().Be(HttpStatusCode.OK);

            var order1 = (await responses[0].Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;
            var order2 = (await responses[1].Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            order1.PublicOrderToken.Should().Be(order2.PublicOrderToken);
            order1.OrderNumber.Should().Be(order2.OrderNumber);

            // Verify exactly one order exists in DB
            using (var scope = _factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<Tablo.Infrastructure.Persistence.ApplicationDbContext>();
                var ordersCount = await db.Orders
                    .IgnoreQueryFilters()
                    .CountAsync(o => o.RestaurantId == owner.Tenant.Id && o.IdempotencyToken == idempotencyToken);

                ordersCount.Should().Be(1);
            }
        }
    }
}
