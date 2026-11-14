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
using Tablo.Application.Common.Models;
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

        [Fact]
        public async Task PlanPublishingAndEntitlementSnapshot_AssignedRestaurantRetainsAccessUntilExplicitApply()
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var publicClient = _factory.CreateClient();

            // 1. Platform Admin creates and publishes a test plan
            var planSlugSuffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var planName = $"Test Plan {planSlugSuffix}";
            var createPlanReq = new CreateSubscriptionPlanRequest(
                Name: planName,
                Description: "Test plan for snapshot verification",
                AnnualPrice: 12000m,
                Currency: "INR",
                IsActive: true,
                IsPublic: true,
                IsRecommended: false,
                DisplayOrder: 99,
                IncludedModules: new List<string> { AppModules.DigitalMenu }
            );

            var createPlanRes = await adminClient.PostAsJsonAsync("/api/v1/platformadmin/plans", createPlanReq);
            createPlanRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var createdPlan = (await createPlanRes.Content.ReadFromJsonAsync<ApiResponse<SubscriptionPlanResponse>>())!.Data!;
            createdPlan.Id.Should().NotBeEmpty();

            // 2. Confirm public overview endpoint shows the published plan
            var publicPlansRes = await publicClient.GetAsync("/api/v1/public/plans");
            publicPlansRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var publicPlans = (await publicPlansRes.Content.ReadFromJsonAsync<ApiResponse<IReadOnlyList<PublicPlanResponse>>>())!.Data!;
            publicPlans.Should().Contain(p => p.Id == createdPlan.Id && p.Name == planName && p.IncludedModules.Contains(AppModules.DigitalMenu));

            // 3. Create a test restaurant and assign the plan to it
            var restroSuffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var (_, qrToken, restaurantId) = await CreateRestaurantWithModulesAsync(restroSuffix, new List<string> { AppModules.DigitalMenu });

            var assignReq = new AssignRestaurantPlanRequest(
                PlanId: createdPlan.Id,
                SubscriptionStartUtc: DateTime.UtcNow,
                SubscriptionEndUtc: DateTime.UtcNow.AddYears(1),
                ModuleOverrides: null
            );
            var assignRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription", assignReq);
            assignRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // Verify restaurant has DigitalMenu and NOT OnlineOrdering
            var subRes1 = await adminClient.GetAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription");
            subRes1.StatusCode.Should().Be(HttpStatusCode.OK);
            var subDetails1 = (await subRes1.Content.ReadFromJsonAsync<ApiResponse<RestaurantSubscriptionDetailsDto>>())!.Data!;
            subDetails1.EffectiveModules.Should().Contain(AppModules.DigitalMenu);
            subDetails1.EffectiveModules.Should().NotContain(AppModules.OnlineOrdering);

            // 4. Edit plan's included modules to add OnlineOrdering
            var updatePlanReq = new UpdateSubscriptionPlanRequest(
                Name: planName,
                Description: "Updated plan with online ordering",
                AnnualPrice: 15000m,
                Currency: "INR",
                IsActive: true,
                IsPublic: true,
                IsRecommended: false,
                DisplayOrder: 99,
                IncludedModules: new List<string> { AppModules.DigitalMenu, AppModules.OnlineOrdering }
            );
            var updatePlanRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/plans/{createdPlan.Id}", updatePlanReq);
            updatePlanRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 5. Verify the assigned restaurant keeps its existing access snapshot (OnlineOrdering NOT enabled yet)
            var subRes2 = await adminClient.GetAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription");
            subRes2.StatusCode.Should().Be(HttpStatusCode.OK);
            var subDetails2 = (await subRes2.Content.ReadFromJsonAsync<ApiResponse<RestaurantSubscriptionDetailsDto>>())!.Data!;
            subDetails2.EffectiveModules.Should().Contain(AppModules.DigitalMenu);
            subDetails2.EffectiveModules.Should().NotContain(AppModules.OnlineOrdering);

            // Customer accessing online ordering menu is still blocked
            var menuRes1 = await publicClient.GetAsync($"/api/v1/public/menu/{qrToken}");
            menuRes1.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // 6. Explicitly trigger apply-to-restaurants
            var applyRes = await adminClient.PostAsync($"/api/v1/platformadmin/plans/{createdPlan.Id}/apply-to-restaurants", null);
            applyRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 7. Now the assigned restaurant receives the updated modules
            var subRes3 = await adminClient.GetAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription");
            subRes3.StatusCode.Should().Be(HttpStatusCode.OK);
            var subDetails3 = (await subRes3.Content.ReadFromJsonAsync<ApiResponse<RestaurantSubscriptionDetailsDto>>())!.Data!;
            subDetails3.EffectiveModules.Should().Contain(AppModules.DigitalMenu);
            subDetails3.EffectiveModules.Should().Contain(AppModules.OnlineOrdering);

            var menuRes2 = await publicClient.GetAsync($"/api/v1/public/menu/{qrToken}");
            menuRes2.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task SuperAdmin_FeatureOverrides_RecordsPreviousAndNewValuesInAuditLog_AndValidatesDependencies()
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var (ownerClient, _, restaurantId) = await CreateRestaurantWithModulesAsync(suffix, new List<string> { AppModules.DigitalMenu });

            // 1. Dependency Validation: Attempting to enable CollectionScanner without OnlineOrdering must return BadRequest
            var invalidAssignReq = new AssignRestaurantPlanRequest(
                PlanId: null,
                SubscriptionStartUtc: DateTime.UtcNow,
                SubscriptionEndUtc: DateTime.UtcNow.AddYears(1),
                ModuleOverrides: new Dictionary<string, ModuleOverrideState>
                {
                    { AppModules.CollectionScanner, ModuleOverrideState.Enabled },
                    { AppModules.OnlineOrdering, ModuleOverrideState.Disabled }
                }
            );
            var invalidRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription", invalidAssignReq);
            invalidRes.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // 2. Atomically apply valid feature override changes: Enable CounterBilling and Reports
            var validAssignReq = new AssignRestaurantPlanRequest(
                PlanId: null,
                SubscriptionStartUtc: DateTime.UtcNow,
                SubscriptionEndUtc: DateTime.UtcNow.AddYears(1),
                ModuleOverrides: new Dictionary<string, ModuleOverrideState>
                {
                    { AppModules.DigitalMenu, ModuleOverrideState.Enabled },
                    { AppModules.CounterBilling, ModuleOverrideState.Enabled },
                    { AppModules.Reports, ModuleOverrideState.Enabled }
                }
            );
            var validRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription", validAssignReq);
            validRes.StatusCode.Should().Be(HttpStatusCode.OK);

            var subDetails = (await validRes.Content.ReadFromJsonAsync<ApiResponse<RestaurantSubscriptionDetailsDto>>())!.Data!;
            subDetails.EffectiveModules.Should().Contain(new[] { AppModules.DigitalMenu, AppModules.CounterBilling, AppModules.Reports });
            subDetails.EffectiveModules.Should().NotContain(AppModules.OnlineOrdering);

            // Verify EffectiveReason explains why each feature is on or off
            var counterMod = subDetails.Modules.First(m => m.ModuleKey == AppModules.CounterBilling);
            counterMod.EffectiveEnabled.Should().BeTrue();
            counterMod.EffectiveReason.Should().Contain("Always enabled");

            // 3. Verify audit log captures previous and new values
            var auditRes = await adminClient.GetAsync($"/api/v1/platformadmin/audit-logs?restaurantId={restaurantId}&action=11");
            auditRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var auditData = (await auditRes.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<AuditLogResponse>>>())!.Data!;
            auditData.Items.Should().NotBeEmpty();

            var latestLog = auditData.Items.First();
            latestLog.Action.Should().Be(11); // RestaurantModuleOverrideChanged
            latestLog.Details.Should().Contain("CounterBilling");
            latestLog.Details.Should().Contain("Override: ");
        }

        [Fact]
        public async Task SuperAdmin_BlockAndRestoreRestaurant_RecordsAuditReason_AndBlocksAllModules()
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var (ownerClient, qrToken, restaurantId) = await CreateRestaurantWithModulesAsync(suffix, AppModules.All.ToList());
            var publicClient = _factory.CreateClient();

            // 1. Block restaurant with an administrative reason
            var blockReason = "Audit: Terms of service review";
            var blockRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/access/block", new UpdateAccessStatusRequest(blockReason));
            blockRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 2. Verify all operations are denied while blocked
            var menuRes = await publicClient.GetAsync($"/api/v1/public/digital-menu/{qrToken}");
            menuRes.StatusCode.Should().Be(HttpStatusCode.BadRequest); // Throws DomainException("Menu Currently Unavailable")

            var orderingMenuRes = await publicClient.GetAsync($"/api/v1/public/menu/{qrToken}");
            orderingMenuRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);

            // 3. Verify audit log has reason
            var auditRes = await adminClient.GetAsync($"/api/v1/platformadmin/audit-logs?restaurantId={restaurantId}&action=5");
            auditRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var auditData = (await auditRes.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<AuditLogResponse>>>())!.Data!;
            auditData.Items.Should().Contain(a => a.Reason == blockReason);

            // 4. Restore access with reason
            var restoreReason = "Review cleared by administrator";
            var restoreRes = await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/access/restore", new UpdateAccessStatusRequest(restoreReason));
            restoreRes.StatusCode.Should().Be(HttpStatusCode.OK);

            // 5. Operations resume
            var restoredMenuRes = await publicClient.GetAsync($"/api/v1/public/digital-menu/{qrToken}");
            restoredMenuRes.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task SuperAdmin_RestaurantStaffCannotChangeEntitlements_Forbidden()
        {
            var suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var (ownerClient, _, restaurantId) = await CreateRestaurantWithModulesAsync(suffix, new List<string> { AppModules.DigitalMenu });

            // Staff/Owner attempts to call platform admin subscription endpoint
            var assignReq = new AssignRestaurantPlanRequest(
                PlanId: null,
                SubscriptionStartUtc: DateTime.UtcNow,
                SubscriptionEndUtc: DateTime.UtcNow.AddYears(1),
                ModuleOverrides: new Dictionary<string, ModuleOverrideState>
                {
                    { AppModules.CounterBilling, ModuleOverrideState.Enabled }
                }
            );

            var forbiddenRes = await ownerClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription", assignReq);
            forbiddenRes.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task SuperAdmin_DirectoryFilters_StatusAndSubscriptionExpiry()
        {
            var adminClient = _factory.CreateClient();
            var adminToken = await GetPlatformAdminTokenAsync(adminClient);
            adminClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

            var suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
            var (_, _, restaurantId) = await CreateRestaurantWithModulesAsync(suffix, new List<string> { AppModules.DigitalMenu });

            // Set active subscription ending in 15 days (expiring soon)
            var assignReq = new AssignRestaurantPlanRequest(
                PlanId: null,
                SubscriptionStartUtc: DateTime.UtcNow.AddMonths(-11),
                SubscriptionEndUtc: DateTime.UtcNow.AddDays(15),
                ModuleOverrides: null
            );
            await adminClient.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurantId}/subscription", assignReq);

            // Filter for expiring_soon
            var filterRes = await adminClient.GetAsync("/api/v1/platformadmin/restaurants?expiryStatus=expiring_soon");
            filterRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var pageData = (await filterRes.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>())!.Data!;
            pageData.Items.Should().Contain(r => r.Id == restaurantId);

            // Check Dashboard Summary returns metrics
            var dashRes = await adminClient.GetAsync("/api/v1/platformadmin/dashboard");
            dashRes.StatusCode.Should().Be(HttpStatusCode.OK);
            var summary = (await dashRes.Content.ReadFromJsonAsync<ApiResponse<PlatformDashboardSummary>>())!.Data!;
            summary.TotalRestaurants.Should().BeGreaterThan(0);
            summary.ExpiringSoonSubscriptions.Should().BeGreaterThan(0);
        }
    }
}
