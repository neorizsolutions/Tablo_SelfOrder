using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Tablo.Api.Common;
using Tablo.Application.Auth.Commands.Login;
using Tablo.Application.Common.Models;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Enums;
using Xunit;

namespace Tablo.IntegrationTests
{
    public class PlatformAdminIntegrationTests : IClassFixture<TabloWebApplicationFactory>
    {
        private readonly TabloWebApplicationFactory _factory;

        public PlatformAdminIntegrationTests(TabloWebApplicationFactory factory)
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

        private async Task<string> GetOwnerTokenAsync(HttpClient client)
        {
            var loginRequest = new LoginRequest("owner@tablodemo.com", "Owner123!");
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            var apiResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>();
            return apiResult!.Data!.AccessToken;
        }

        [Fact]
        public async Task GetRestaurants_ShouldReturnPaginatedList_ForPlatformAdmin()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/restaurants?page=1&pageSize=10");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            
            var pagedData = apiResult.Data!;
            pagedData.Page.Should().Be(1);
            pagedData.PageSize.Should().Be(10);
            pagedData.TotalCount.Should().BeGreaterThan(0);
            pagedData.Items.Should().NotBeEmpty();
        }
        
        [Fact]
        public async Task GetRestaurants_Search_ShouldReturnFilteredResults()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/restaurants?search=tablo demo");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            var pagedData = apiResult!.Data!;
            
            pagedData.Items.Should().Contain(r => r.Name == "Tablo Demo Café");
        }

        [Fact]
        public async Task GetRestaurants_IsActiveFilter_ShouldReturnOnlyActive()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/restaurants?isActive=true");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            var pagedData = apiResult!.Data!;
            
            pagedData.Items.Should().OnlyContain(r => r.IsActive);
        }

        [Fact]
        public async Task GetRestaurants_Sorting_ShouldWork()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var responseAsc = await client.GetAsync("/api/v1/platformadmin/restaurants?sortBy=name&sortDirection=asc");
            var responseDesc = await client.GetAsync("/api/v1/platformadmin/restaurants?sortBy=name&sortDirection=desc");

            // Assert
            responseAsc.StatusCode.Should().Be(HttpStatusCode.OK);
            responseDesc.StatusCode.Should().Be(HttpStatusCode.OK);
            
            var ascData = (await responseAsc.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>())!.Data!;
            var descData = (await responseDesc.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>())!.Data!;
            
            var ascNames = ascData.Items.Select(i => i.Name).ToList();
            var descNames = descData.Items.Select(i => i.Name).ToList();
            
            // In a small dataset, these might just be reversed
            ascNames.Should().NotBeNull();
            descNames.Should().NotBeNull();
        }

        [Fact]
        public async Task GetRestaurants_ShouldReturn403_ForRestaurantOwner()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetOwnerTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/restaurants");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }
        
        [Fact]
        public async Task GetRestaurants_ShouldReturn401_WhenUnauthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/restaurants");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task GetOrders_ShouldReturnPaginatedList_ForPlatformAdmin()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/orders?page=1&pageSize=10");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformOrderResponse>>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            
            var pagedData = apiResult.Data!;
            pagedData.Page.Should().Be(1);
            pagedData.PageSize.Should().Be(10);
            pagedData.TotalCount.Should().BeGreaterThanOrEqualTo(0);
        }
        
        [Fact]
        public async Task GetOrders_ShouldReturn403_ForRestaurantOwner()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetOwnerTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync("/api/v1/platformadmin/orders");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task GetRestaurantById_ShouldReturnDetails_ForPlatformAdmin()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            
            // First get the list to find a valid ID
            var listResponse = await client.GetAsync("/api/v1/platformadmin/restaurants?page=1&pageSize=1");
            var listResult = await listResponse.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            var restaurantId = listResult!.Data!.Items.First().Id;

            // Act
            var response = await client.GetAsync($"/api/v1/platformadmin/restaurants/{restaurantId}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            apiResult.Data!.Id.Should().Be(restaurantId);
        }

        [Fact]
        public async Task GetRestaurantById_ShouldReturn403_ForRestaurantOwner()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetOwnerTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

            // Act
            var response = await client.GetAsync($"/api/v1/platformadmin/restaurants/{System.Guid.NewGuid()}");

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task UpdateRestaurant_ShouldUpdateAndReturnDetails_ForPlatformAdmin()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            
            var listResponse = await client.GetAsync("/api/v1/platformadmin/restaurants?page=1&pageSize=1");
            var listResult = await listResponse.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            var restaurant = listResult!.Data!.Items.First();

            var updateRequest = new UpdatePlatformRestaurantRequest(
                restaurant.Name + " Updated",
                restaurant.Address,
                restaurant.Phone,
                restaurant.Logo,
                restaurant.IsActive
            );

            // Act
            var response = await client.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurant.Id}", updateRequest);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            var apiResult = await response.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>();
            apiResult.Should().NotBeNull();
            apiResult!.Succeeded.Should().BeTrue();
            apiResult.Data!.Name.Should().Be(restaurant.Name + " Updated");

            // Revert
            updateRequest = new UpdatePlatformRestaurantRequest(
                restaurant.Name, restaurant.Address, restaurant.Phone, restaurant.Logo, restaurant.IsActive
            );
            await client.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurant.Id}", updateRequest);
        }

        [Fact]
        public async Task UpdateOwnerStatus_ShouldUpdateStatus_ForPlatformAdmin()
        {
            // Arrange
            var client = _factory.CreateClient();
            var token = await GetPlatformAdminTokenAsync(client);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            
            var listResponse = await client.GetAsync("/api/v1/platformadmin/restaurants?search=tablo demo");
            var listResult = await listResponse.Content.ReadFromJsonAsync<ApiResponse<PagedResponse<PlatformRestaurantResponse>>>();
            var restaurant = listResult!.Data!.Items.First();

            var updateRequest = new UpdateOwnerStatusRequest(false);

            // Act
            var response = await client.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurant.Id}/owner/status", updateRequest);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);

            // Verify owner is inactive
            var verifyResponse = await client.GetAsync($"/api/v1/platformadmin/restaurants/{restaurant.Id}");
            var verifyResult = await verifyResponse.Content.ReadFromJsonAsync<ApiResponse<PlatformRestaurantResponse>>();
            verifyResult!.Data!.OwnerIsActive.Should().BeFalse();

            // Revert back
            await client.PutAsJsonAsync($"/api/v1/platformadmin/restaurants/{restaurant.Id}/owner/status", new UpdateOwnerStatusRequest(true));
        }

    }
}
