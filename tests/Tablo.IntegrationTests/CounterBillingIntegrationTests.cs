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
using Tablo.Application.CounterBilling;
using Tablo.Application.Menu;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Common;
using Tablo.Domain.Entities;
using Tablo.Domain.Enums;
using Tablo.Infrastructure.Persistence;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class CounterBillingIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public CounterBillingIntegrationTests(TabloWebApplicationFactory factory)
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

        private async Task<(HttpClient Client, Guid RestaurantId, string OwnerToken)> CreateRestaurantWithModulesAsync(
            string suffix,
            List<string> modules)
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var createReq = new CreatePlatformRestaurantRequest(
                RestaurantName: $"CounterRestro_{suffix}",
                OwnerUsername: $"owner_{suffix}",
                OwnerEmail: $"counter_owner_{suffix}@tablo.com",
                OwnerPassword: "SecurePassword123!",
                EnabledModules: modules
            );

            var createRes = await adminClient.PostAsJsonAsync("/api/v1/platformadmin/restaurants", createReq);
            createRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var createdData = (await createRes.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>())!.Data!;

            var ownerClient = _factory.CreateClient();
            var ownerLoginRes = await ownerClient.PostAsJsonAsync("/api/v1/auth/login", new LoginRequest($"counter_owner_{suffix}@tablo.com", "SecurePassword123!"));
            ownerLoginRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var ownerLoginData = (await ownerLoginRes.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            ownerClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ownerLoginData.AccessToken);
            return (ownerClient, createdData.Id, ownerLoginData.AccessToken);
        }

        [Fact]
        public async Task CounterBilling_WhenModuleEnabled_CanSubmitCashBill_CreatesPaidOrderAndDeductsStock()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var (client, restaurantId, _) = await CreateRestaurantWithModulesAsync(
                suffix,
                new List<string> { AppModules.CounterBilling, AppModules.Reports });

            // Create category and item with stock tracking
            var catRes = await client.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest(
                Name: "Beverages",
                Description: null,
                DisplayOrder: 1,
                IsActive: true
            ));
            catRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            var itemRes = await client.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: catId,
                Name: "Cold Brew",
                Description: null,
                Price: 80.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1,
                StockTrackingEnabled: true,
                StockQuantity: 10,
                LowStockThreshold: 2
            ));
            itemRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            // Submit Counter Bill
            var idempotencyKey = Guid.NewGuid().ToString();
            var billReq = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = itemId, Quantity = 2 }
                },
                AmountTendered = 200.00m,
                CustomerName = "John Doe",
                CustomerPhone = "9998887777",
                IdempotencyKey = idempotencyKey
            };

            var billRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            billRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var bill = (await billRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;

            bill.Should().NotBeNull();
            bill.Total.Should().Be(160.00m);
            bill.AmountTendered.Should().Be(200.00m);
            bill.ChangeGiven.Should().Be(40.00m);
            bill.PaymentMethod.Should().Be("Cash");
            bill.CustomerName.Should().Be("John Doe");

            // Verify Database: stock decremented from 10 to 8
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var dbItem = await db.MenuItems.IgnoreQueryFilters().FirstAsync(i => i.Id == itemId);
            dbItem.StockQuantity.Should().Be(8);

            var dbOrder = await db.Orders.IgnoreQueryFilters().FirstAsync(o => o.Id == bill.OrderId);
            dbOrder.Status.Should().Be(OrderStatus.Paid);
            dbOrder.PaymentStatus.Should().Be(PaymentStatus.Paid);
            dbOrder.Channel.Should().Be(OrderChannel.Counter);

            // Test retrieval for reprint
            var getBillRes = await client.GetAsync($"/api/v1/counter/billing/bills/{bill.OrderId}");
            getBillRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var fetchedBill = (await getBillRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
            fetchedBill.OrderId.Should().Be(bill.OrderId);
            fetchedBill.OrderNumber.Should().Be(bill.OrderNumber);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CounterBilling_PrintBeforePayment_SettlementIsAtomicAndRetrySafe(bool mixed)
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var (client, restaurantId, _) = await CreateRestaurantWithModulesAsync(suffix, new() { AppModules.CounterBilling, AppModules.Reports });
            var catRes = await client.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Food", null, 1, true));
            catRes.EnsureSuccessStatusCode();
            var category = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;
            var itemRes = await client.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: category.Id, Name: "Meal", Description: null, Image: null, Price: 100m,
                IsAvailable: true, IsActive: true, DisplayOrder: 1, StockTrackingEnabled: true, StockQuantity: 10, LowStockThreshold: 2));
            itemRes.EnsureSuccessStatusCode();
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;
            var submit = new SubmitCounterBillRequest { DeferPayment = true, IdempotencyKey = Guid.NewGuid().ToString(), Items = new() { new() { MenuItemId = itemId, Quantity = 1 } } };
            var createRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", submit);
            createRes.EnsureSuccessStatusCode();
            var bill = (await createRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
            bill.PaymentStatus.Should().Be("Pending");
            bill.Payments.Should().BeEmpty();
            var unpaidRes = await client.GetFromJsonAsync<ApiResponse<List<CounterBillResponse>>>("/api/v1/counter/billing/bills/unpaid");
            unpaidRes!.Data.Should().Contain(b => b.OrderId == bill.OrderId);
            var parts = mixed ? new List<CounterPaymentDetail> { new() { Method = "Cash", Amount = 20 }, new() { Method = "Card", Amount = 30 }, new() { Method = "UPI", Amount = bill.Total - 50 } }
                : new List<CounterPaymentDetail> { new() { Method = "UPI", Amount = bill.Total } };
            var payment = new CollectCounterPaymentRequest { Payments = parts, CashTendered = mixed ? 50 : 0 };
            // Independent HTTP requests exercise the row lock with separate DbContexts.
            var attempts = await Task.WhenAll(Enumerable.Range(0, 3).Select(_ => client.PostAsJsonAsync($"/api/v1/counter/billing/bills/{bill.OrderId}/payments", payment)));
            foreach (var attempt in attempts)
            {
                attempt.StatusCode.Should().Be(HttpStatusCode.OK);
                var paid = (await attempt.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
                paid.PaymentStatus.Should().Be("Paid");
                paid.Payments.Sum(p => p.Amount).Should().Be(bill.Total);
                paid.ChangeGiven.Should().Be(mixed ? 30 : 0);
            }
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var payments = await db.Payments.IgnoreQueryFilters().Where(p => p.OrderId == bill.OrderId).ToListAsync();
            payments.Should().HaveCount(parts.Count);
            payments.Sum(p => p.Amount).Should().Be(bill.Total);
            (await db.MenuItems.IgnoreQueryFilters().SingleAsync(i => i.Id == itemId)).StockQuantity.Should().Be(9);
            var retryRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", submit);
            retryRes.EnsureSuccessStatusCode();
            (await retryRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!.PaymentStatus.Should().Be("Paid");
        }

        [Fact]
        public async Task CounterBilling_WhenModuleDisabled_ReturnsForbidden()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            // Restaurant without CounterBilling
            var (client, _, _) = await CreateRestaurantWithModulesAsync(
                suffix,
                new List<string> { AppModules.DigitalMenu });

            var billReq = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = Guid.NewGuid(), Quantity = 1 }
                },
                AmountTendered = 100.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var billRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            billRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task CounterBilling_IdempotencyRecovery_ReturnsOriginalBill()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var (client, _, _) = await CreateRestaurantWithModulesAsync(
                suffix,
                new List<string> { AppModules.CounterBilling });

            var catRes = await client.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest(
                Name: "Snacks",
                Description: null,
                DisplayOrder: 1,
                IsActive: true
            ));
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            var itemRes = await client.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: catId,
                Name: "Samosa",
                Description: null,
                Price: 25.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1,
                StockTrackingEnabled: true,
                StockQuantity: 50,
                LowStockThreshold: 5
            ));
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            var key = "RETRY-KEY-" + Guid.NewGuid().ToString();
            var billReq = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = itemId, Quantity = 2 }
                },
                AmountTendered = 50.00m,
                IdempotencyKey = key
            };

            var firstRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            firstRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var bill1 = (await firstRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;

            // Duplicate submission with same key
            var secondRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            secondRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var bill2 = (await secondRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;

            bill2.OrderId.Should().Be(bill1.OrderId);
            bill2.OrderNumber.Should().Be(bill1.OrderNumber);

            // Reusing key with different contents must be rejected
            var alteredReq = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = itemId, Quantity = 3 }
                },
                AmountTendered = 100.00m,
                IdempotencyKey = key
            };
            var alteredRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", alteredReq);
            alteredRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task CounterBilling_WhenModuleDisabled_CanStillRetrieveHistoricalBillForReprint()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            // 1. Initially provision restaurant WITH CounterBilling so a counter sale can be made
            var (client, restaurantId, _) = await CreateRestaurantWithModulesAsync(
                suffix,
                new List<string> { AppModules.CounterBilling });

            var catRes = await client.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest(
                Name: "Sides",
                Description: null,
                DisplayOrder: 1,
                IsActive: true
            ));
            var catId = (await catRes.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!.Id;

            var itemRes = await client.PostAsJsonAsync("/api/v1/menu/items", new CreateMenuItemRequest(
                MenuCategoryId: catId,
                Name: "Fries",
                Description: null,
                Price: 50.00m,
                Image: null,
                IsAvailable: true,
                IsActive: true,
                DisplayOrder: 1,
                StockTrackingEnabled: false,
                StockQuantity: null,
                LowStockThreshold: null
            ));
            var itemId = (await itemRes.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>())!.Data!.Id;

            var billReq = new SubmitCounterBillRequest
            {
                Items = new List<CounterBillItemRequest>
                {
                    new CounterBillItemRequest { MenuItemId = itemId, Quantity = 1 }
                },
                AmountTendered = 100.00m,
                IdempotencyKey = Guid.NewGuid().ToString()
            };

            var billRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            billRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var bill = (await billRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;

            // 2. Platform Admin now DISABLES CounterBilling module for this restaurant
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var updateRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}", new UpdatePlatformRestaurantRequest(
                Name: $"Restro_{suffix}",
                Address: null,
                Phone: null,
                Logo: null,
                IsActive: true,
                EnabledModules: new List<string> { AppModules.DigitalMenu } // CounterBilling removed
            ));
            updateRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 3. New counter sales should now be rejected with 403 Forbidden
            var newSaleRes = await client.PostAsJsonAsync("/api/v1/counter/billing/submit", billReq);
            newSaleRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // With OnlineOrdering disabled, the Orders endpoint also returns 403 Forbidden
            var ordersEndpointRes = await client.GetAsync("/api/v1/orders");
            ordersEndpointRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // 4. BUT historical receipt lookup and reprint by ID and by order number MUST succeed (200 OK)
            var getByIdRes = await client.GetAsync($"/api/v1/counter/billing/bills/{bill.OrderId}");
            getByIdRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var fetchedById = (await getByIdRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
            fetchedById.OrderId.Should().Be(bill.OrderId);
            fetchedById.AmountTendered.Should().Be(100.00m);
            fetchedById.ChangeGiven.Should().Be(50.00m);

            var getByNumRes = await client.GetAsync($"/api/v1/counter/billing/bills/by-number/{bill.OrderNumber}");
            getByNumRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var fetchedByNum = (await getByNumRes.Content.ReadFromJsonAsync<ApiResponse<CounterBillResponse>>())!.Data!;
            fetchedByNum.OrderNumber.Should().Be(bill.OrderNumber);

            // 5. Tenant isolation check: Another restaurant cannot retrieve Restaurant A's receipt
            var otherSuffix = Guid.NewGuid().ToString("N").Substring(0, 8);
            var (otherClient, _, _) = await CreateRestaurantWithModulesAsync(
                otherSuffix,
                new List<string> { AppModules.CounterBilling });

            var otherGetByIdRes = await otherClient.GetAsync($"/api/v1/counter/billing/bills/{bill.OrderId}");
            otherGetByIdRes.StatusCode.Should().Be(HttpStatusCode.NotFound);

            var otherGetByNumRes = await otherClient.GetAsync($"/api/v1/counter/billing/bills/by-number/{bill.OrderNumber}");
            otherGetByNumRes.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
