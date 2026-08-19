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
using Tablu.Application.Employees.Commands.CreateEmployee;
using Tablu.Application.Restaurants;
using Tablu.Application.Tables;
using Xunit;

namespace Tablu.IntegrationTests
{
    public class TableAndQrIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
    {
        private readonly WebApplicationFactory<Program> _factory;

        public TableAndQrIntegrationTests(WebApplicationFactory<Program> factory)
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
        public async Task TableCrud_ShouldWorkCorrectly_WhenAuthenticatedAndAuthorized()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // 1. Create Table
            var createRequest = new CreateTableRequest(TableNumber: "Table 1", IsActive: true);
            var createResponse = await authClient.PostAsJsonAsync("/api/v1/tables", createRequest);
            createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            createResult!.Succeeded.Should().BeTrue();
            createResult.Data!.TableNumber.Should().Be("Table 1");
            createResult.Data.IsActive.Should().BeTrue();
            createResult.Data.QrToken.Should().NotBeNullOrEmpty();

            var tableId = createResult.Data.Id;

            // 2. Get Single Table
            var getResponse = await authClient.GetAsync($"/api/v1/tables/{tableId}");
            getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var getResult = await getResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            getResult!.Succeeded.Should().BeTrue();
            getResult.Data!.TableNumber.Should().Be("Table 1");

            // 3. Update Table
            var updateRequest = new UpdateTableRequest(TableNumber: "Table 1 Updated", IsActive: true);
            var updateResponse = await authClient.PutAsJsonAsync($"/api/v1/tables/{tableId}", updateRequest);
            updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var updateResult = await updateResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            updateResult!.Succeeded.Should().BeTrue();
            updateResult.Data!.TableNumber.Should().Be("Table 1 Updated");

            // 4. Deactivate Table
            var deactivateResponse = await authClient.PostAsync($"/api/v1/tables/{tableId}/deactivate", null);
            deactivateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var deactivateResult = await deactivateResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            deactivateResult!.Data!.IsActive.Should().BeFalse();

            // 5. Activate Table
            var activateResponse = await authClient.PostAsync($"/api/v1/tables/{tableId}/activate", null);
            activateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var activateResult = await activateResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            activateResult!.Data!.IsActive.Should().BeTrue();

            // 6. Regenerate QR Token
            var oldToken = activateResult.Data.QrToken;
            var regenResponse = await authClient.PostAsync($"/api/v1/tables/{tableId}/qr/regenerate", null);
            regenResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var regenResult = await regenResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>();
            regenResult!.Data!.QrToken.Should().NotBe(oldToken);

            // 7. Delete Table
            var deleteResponse = await authClient.DeleteAsync($"/api/v1/tables/{tableId}");
            deleteResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            // 8. Try fetching deleted table -> KeyNotFoundException returns 404
            var getDeletedResponse = await authClient.GetAsync($"/api/v1/tables/{tableId}");
            getDeletedResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task TableCrud_ShouldReturnUnauthorized_WhenRequestIsUnauthenticated()
        {
            // Arrange
            var client = _factory.CreateClient();
            var id = Guid.NewGuid();

            // Act & Assert
            (await client.GetAsync("/api/v1/tables")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.GetAsync($"/api/v1/tables/{id}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("Num"))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.PutAsJsonAsync($"/api/v1/tables/{id}", new UpdateTableRequest("Num", true))).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            (await client.DeleteAsync($"/api/v1/tables/{id}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task TableCrud_ShouldReturnForbidden_WhenUserLacksRequiredPermission()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // Create a Waiter (lacks table.create, table.update, table.delete)
            var createEmployeeRequest = new CreateEmployeeRequest(
                Username: $"waiter_{suffix}",
                Email: $"waiter_{suffix}@tablu.com",
                Password: "SecurePassword123!",
                RoleName: "Waiter"
            );
            var createResponse = await authClient.PostAsJsonAsync("/api/v1/employees", createEmployeeRequest);
            createResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            // Login as Waiter
            var loginRequest = new LoginRequest(createEmployeeRequest.Email, createEmployeeRequest.Password);
            var loginResponse = await client.PostAsJsonAsync("/api/v1/auth/login", loginRequest);
            var waiterAuth = (await loginResponse.Content.ReadFromJsonAsync<ApiResponse<LoginResponse>>())!.Data!;

            var waiterClient = _factory.CreateClient();
            waiterClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", waiterAuth.AccessToken);

            // Act & Assert
            (await waiterClient.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("1"))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        [Fact]
        public async Task Tables_ShouldEnforceStrictTenantIsolation()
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

            // 1. Restaurant A creates Table A
            var createAResponse = await clientA.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("Table A"));
            createAResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var tableA = (await createAResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // 2. Restaurant B creates Table B
            var createBResponse = await clientB.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("Table B"));
            createBResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var tableB = (await createBResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // 3. Restaurant A fetches Table B -> Not Found (isolated)
            (await clientA.GetAsync($"/api/v1/tables/{tableB.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 4. Restaurant A attempts to update Table B -> Not Found
            (await clientA.PutAsJsonAsync($"/api/v1/tables/{tableB.Id}", new UpdateTableRequest("Hacked", true))).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 5. Restaurant A attempts to delete Table B -> Not Found
            (await clientA.DeleteAsync($"/api/v1/tables/{tableB.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);

            // 6. Restaurant A attempts to regenerate QR for Table B -> Not Found
            (await clientA.PostAsync($"/api/v1/tables/{tableB.Id}/qr/regenerate", null)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task PublicQrResolution_ShouldBeSecureAndValidateState()
        {
            // Arrange
            var client = _factory.CreateClient();
            var suffix = Guid.NewGuid().ToString().Substring(0, 8);
            var auth = await OnboardOwnerAsync(client, suffix);

            var authClient = _factory.CreateClient();
            authClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);

            // Create Table
            var createResponse = await authClient.PostAsJsonAsync("/api/v1/tables", new CreateTableRequest("Table 1", IsActive: true));
            var table = (await createResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            // 1. Resolve Valid Active Table -> Success
            var resolveResponse = await client.GetAsync($"/api/v1/public/qr/{table.QrToken}");
            resolveResponse.StatusCode.Should().Be(HttpStatusCode.OK);
            var resolveResult = await resolveResponse.Content.ReadFromJsonAsync<ApiResponse<QrResolutionResponse>>();
            resolveResult!.Succeeded.Should().BeTrue();
            resolveResult.Data!.RestaurantName.Should().Be($"Restro_{suffix}");
            resolveResult.Data.TableNumber.Should().Be("Table 1");
            resolveResult.Data.IsOrderingEnabled.Should().BeTrue(); // default enabled

            // 2. Resolve Inactive Table -> Bad Request (400)
            var deactivateResponse = await authClient.PostAsync($"/api/v1/tables/{table.Id}/deactivate", null);
            deactivateResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var resolveInactiveResponse = await client.GetAsync($"/api/v1/public/qr/{table.QrToken}");
            resolveInactiveResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Activate table back
            await authClient.PostAsync($"/api/v1/tables/{table.Id}/activate", null);

            // 3. Disable Ordering in settings -> Bad Request (400)
            var updateSettingsRequest = new UpdateRestaurantSettingsRequest(
                Currency: "INR",
                Timezone: "UTC",
                OrderingEnabled: false,
                TaxEnabled: false,
                TaxRate: 0,
                ServiceChargeEnabled: false,
                ServiceChargeRate: 0
            );
            var updateSettingsResponse = await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsRequest);
            updateSettingsResponse.StatusCode.Should().Be(HttpStatusCode.OK);

            var resolveDisabledOrderingResponse = await client.GetAsync($"/api/v1/public/qr/{table.QrToken}");
            resolveDisabledOrderingResponse.StatusCode.Should().Be(HttpStatusCode.BadRequest);

            // Enable ordering back
            updateSettingsRequest = updateSettingsRequest with { OrderingEnabled = true };
            await authClient.PutAsJsonAsync("/api/v1/settings", updateSettingsRequest);

            // 4. Regenerate QR token -> Old token fails (BadRequest or NotFound), New token succeeds
            var regenResponse = await authClient.PostAsync($"/api/v1/tables/{table.Id}/qr/regenerate", null);
            var updatedTable = (await regenResponse.Content.ReadFromJsonAsync<ApiResponse<TableResponse>>())!.Data!;

            var oldTokenResolve = await client.GetAsync($"/api/v1/public/qr/{table.QrToken}");
            oldTokenResolve.StatusCode.Should().Be(HttpStatusCode.NotFound); // token no longer resolves

            var newTokenResolve = await client.GetAsync($"/api/v1/public/qr/{updatedTable.QrToken}");
            newTokenResolve.StatusCode.Should().Be(HttpStatusCode.OK);
        }
    }
}
