using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Tablo.Api;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Auth.Commands.RegisterOwner;
using Tablo.Application.Employees.Commands.CreateEmployee;
using Tablo.Application.Menu;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class MenuIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public MenuIntegrationTests(TabloWebApplicationFactory factory)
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
        public async Task MenuCategoryAndItemCrud_ShouldWorkCorrectly_WhenAuthorized()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // 1. Create Category
            var createCatReq = new CreateMenuCategoryRequest(Name: "Drinks", Description: "Refreshing beverages", DisplayOrder: 1);
            var catResponse = await authClient.PostAsJsonAsync("/api/v1/menu/categories", createCatReq);
            catResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var catResult = await catResponse.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>();
            catResult!.Succeeded.Should().BeTrue();
            catResult.Data!.Name.Should().Be("Drinks");

            var categoryId = catResult.Data.Id;

            // 2. Create Menu Item in category
            var createItemReq = new CreateMenuItemRequest(
                MenuCategoryId: categoryId,
                Name: "Orange Juice",
                Description: "Freshly squeezed oranges",
                Price: 80.00m,
                Image: "https://tablu.com/orange.png",
                IsAvailable: true,
                DisplayOrder: 1
            );
            var itemResponse = await authClient.PostAsJsonAsync("/api/v1/menu/items", createItemReq);
            itemResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var itemResult = await itemResponse.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>();
            itemResult!.Succeeded.Should().BeTrue();
            itemResult.Data!.Name.Should().Be("Orange Juice");
            itemResult.Data.Price.Should().Be(80.00m);

            var itemId = itemResult.Data.Id;

            // 3. Update Menu Item
            var updateItemReq = new UpdateMenuItemRequest(
                MenuCategoryId: categoryId,
                Name: "Orange Juice Updated",
                Description: "Freshly squeezed oranges",
                Price: 90.00m,
                Image: "https://tablu.com/orange.png",
                IsAvailable: false,
                IsActive: true,
                DisplayOrder: 1
            );
            var updateResponse = await authClient.PutAsJsonAsync($"/api/v1/menu/items/{itemId}", updateItemReq);
            updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>();
            updateResult!.Data!.Name.Should().Be("Orange Juice Updated");
            updateResult.Data.Price.Should().Be(90.00m);
            updateResult.Data.IsAvailable.Should().BeFalse();

            // 4. Update Availability
            var availReq = new UpdateAvailabilityRequest(IsAvailable: true);
            var availResponse = await authClient.PostAsJsonAsync($"/api/v1/menu/items/{itemId}/availability", availReq);
            availResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var availResult = await availResponse.Content.ReadFromJsonAsync<ApiResponse<MenuItemResponse>>();
            availResult!.Data!.IsAvailable.Should().BeTrue();

            // 5. Test safe deletion rules
            // Attempting to delete category with items -> must throw DomainException (returns 400 Bad Request)
            var deleteCatFailResponse = await authClient.DeleteAsync($"/api/v1/menu/categories/{categoryId}");
            deleteCatFailResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Delete item (since it has no orders, it will be hard deleted)
            var deleteItemResponse = await authClient.DeleteAsync($"/api/v1/menu/items/{itemId}");
            deleteItemResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            // Verify item is hard deleted (no longer exists in DB)
            var getItemResponse = await authClient.GetAsync($"/api/v1/menu/items/{itemId}");
            getItemResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
            
            // Verify item is absent from GetItemsAsync (list)
            var getItemsResponse = await authClient.GetAsync("/api/v1/menu/items");
            getItemsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var getItemsResult = await getItemsResponse.Content.ReadFromJsonAsync<ApiResponse<IEnumerable<MenuItemResponse>>>();
            getItemsResult!.Data.Should().NotContain(i => i.Id == itemId);
        }

        [Fact]
        public async Task MenuEndpoints_ShouldEnforceStrictTenantIsolation()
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

            // Restaurant A creates Category A
            var resCatA = await clientA.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters A"));
            var catA = (await resCatA.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;

            // Restaurant B creates Category B
            var resCatB = await clientB.PostAsJsonAsync("/api/v1/menu/categories", new CreateMenuCategoryRequest("Starters B"));
            var catB = (await resCatB.Content.ReadFromJsonAsync<ApiResponse<MenuCategoryResponse>>())!.Data!;

            // Restaurant A attempts to fetch Category B -> Not Found
            (await clientA.GetAsync($"/api/v1/menu/categories/{catB.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Restaurant A attempts to update Category B -> Not Found
            (await clientA.PutAsJsonAsync($"/api/v1/menu/categories/{catB.Id}", new UpdateMenuCategoryRequest("Hacked", null, 0, true))).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // Restaurant A attempts to delete Category B -> Not Found
            (await clientA.DeleteAsync($"/api/v1/menu/categories/{catB.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 1. Cross-Tenant Category Check:
            // Restaurant A owner attempts to create a MenuItem referencing Category B -> BadRequest (category not found inside tenant A scope)
            var createItemReq = new CreateMenuItemRequest(
                MenuCategoryId: catB.Id,
                Name: "Biryani A",
                Description: null,
                Price: 150m,
                Image: null
            );
            var crossTenantCreateResponse = await clientA.PostAsJsonAsync("/api/v1/menu/items", createItemReq);
            crossTenantCreateResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }
    }
}
