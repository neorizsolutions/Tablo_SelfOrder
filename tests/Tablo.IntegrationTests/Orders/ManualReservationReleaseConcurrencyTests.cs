using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http.Json;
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
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests.Orders
{
    public class ManualReservationReleaseConcurrencyTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public ManualReservationReleaseConcurrencyTests(TabloWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task<(Guid orderId, string publicToken, Guid menuItemId)> SetupReservationAsync()
        {
            var client = _factory.CreateClient();

            // Setup new tenant
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var req = new RegisterOwnerRequest(
                $"Restro_{suffix}", $"owner_{suffix}", $"rest_{suffix}@example.com", "SecurePassword123!");
            var res = await client.PostAsJsonAsync("/api/v1/auth/register-owner", req);
            var owner = (await res.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            var staffClient = _factory.CreateClient();
            staffClient.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", owner.AccessToken);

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

            var settingsRes = await staffClient.GetAsync("/api/v1/settings");
            var settingsResult = (await settingsRes.Content.ReadFromJsonAsync<ApiResponse<RestaurantSettingsResponse>>())!.Data!;

            using (var s = _factory.Services.CreateScope())
            {
                var sdb = s.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var dbSettings = await sdb.RestaurantSettings.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.RestaurantId == owner.Tenant.Id);
                if (dbSettings != null)
                {
                    dbSettings.PaymentWebhookSecret = "whsec_test_secret";
                    dbSettings.PaymentApiSecret = "sk_test_123";
                    await sdb.SaveChangesAsync();
                }
            }

            var catRes = await staffClient.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Test Category"));
            var cat = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;

            // Create stock-tracked menu item
            var createMenuItemReq = new CreateMenuItemRequest(
                MenuCategoryId: cat.Id,
                Name: "Test Item",
                Description: "Desc",
                Price: 10.0m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 0,
                StockTrackingEnabled: true,
                StockQuantity: 10,
                LowStockThreshold: 2
            );
            var itemRes = await staffClient.PostAsJsonAsync("/api/v1/menu/items", createMenuItemReq);
            var item = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!;

            var checkoutReq = new CreatePublicOrderRequest(
                QrToken: settingsResult.QrToken,
                Items: new[] { new CreateOrderItemRequest(item.Id, 1) },
                IdempotencyToken: Guid.NewGuid().ToString()
            );

            var createOrderRes = await client.PostAsJsonAsync("/api/v1/public/orders", checkoutReq);
            createOrderRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var publicOrder = (await createOrderRes.Content.ReadFromJsonAsync<ApiResponse<PublicOrderResponse>>())!.Data!;

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var dbOrder = await db.Orders.IgnoreQueryFilters().FirstOrDefaultAsync(o => o.PublicOrderToken == publicOrder.PublicOrderToken);
            return (dbOrder!.Id, publicOrder.PublicOrderToken, item.Id);
        }

        [Fact]
        public async Task ConcurrentRelease_And_Payment_ShouldSucceedAtomically()
        {
            var (orderId, publicToken, menuItemId) = await SetupReservationAsync();
            var client = _factory.CreateClient();

            // Setup Payment Intent
            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
            intentRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;

            var verifyReq = new VerifyPaymentRequest(
                OrderId: orderId,
                RazorpayOrderId: intent.TransactionId,
                RazorpayPaymentId: "pay_test_concurrent",
                RazorpaySignature: "test_signature_ok"
            );

            // Execute concurrently
            var t1 = client.PostAsync($"/api/v1/public-orders/{publicToken}/release-reservation", null);
            var t2 = client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq);

            await Task.WhenAll(t1, t2);

            var res1 = await t1;
            var res2 = await t2;

            bool releaseFirst = res1.IsSuccessStatusCode;
            bool paymentFirst = res2.IsSuccessStatusCode;

            // One should succeed, the other should fail. Both shouldn't succeed.
            (releaseFirst || paymentFirst).Should().BeTrue();
            (releaseFirst && paymentFirst).Should().BeFalse();
        }

        [Fact]
        public async Task ConcurrentPaymentAttempts_ShouldSucceedExactlyOnce()
        {
            var (orderId, publicToken, menuItemId) = await SetupReservationAsync();
            var client = _factory.CreateClient();

            var intentRes = await client.PostAsJsonAsync("/api/v1/public/payments/intent", new CreatePaymentIntentRequest(orderId, "Razorpay"));
            var intent = (await intentRes.Content.ReadFromJsonAsync<ApiResponse<PaymentIntentResponse>>())!.Data!;

            var verifyReq = new VerifyPaymentRequest(orderId, intent.TransactionId, "pay_test_1", "sig");

            var tasks = Enumerable.Range(0, 5).Select(_ => client.PostAsJsonAsync("/api/v1/public/payments/verify", verifyReq)).ToList();
            var results = await Task.WhenAll(tasks);

            var successes = results.Count(r => r.IsSuccessStatusCode);
            successes.Should().BeGreaterThan(0); // At least one success, others might return 200 due to Idempotency logic!

            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var payments = await db.Payments.IgnoreQueryFilters().Where(p => p.OrderId == orderId && p.Status == PaymentStatus.Paid).ToListAsync();
            
            // Only 1 payment record should be marked as paid.
            payments.Should().HaveCount(1);
        }
    }
}
