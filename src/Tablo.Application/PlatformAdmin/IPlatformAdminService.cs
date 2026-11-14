using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.PlatformAdmin
{
    public interface IPlatformAdminService
    {
        Task<Tablo.Application.Common.Models.PagedResponse<PlatformRestaurantResponse>> GetRestaurantsAsync(GetPlatformRestaurantsQuery query, CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> GetRestaurantByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> CreateRestaurantAsync(CreatePlatformRestaurantRequest request, CancellationToken cancellationToken = default);
        Task SetRenewalDateAsync(Guid id, DateOnly renewalDate, CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> UpdateRestaurantAsync(Guid id, UpdatePlatformRestaurantRequest request, CancellationToken cancellationToken = default);
        Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>> GetPlatformOrdersAsync(GetPlatformOrdersQuery query, CancellationToken cancellationToken = default);
        Task UpdateOwnerStatusAsync(Guid restaurantId, UpdateOwnerStatusRequest request, CancellationToken cancellationToken = default);
        Task UpdateRestaurantAccessStatusAsync(Guid restaurantId, Tablo.Domain.Enums.AccessStatus status, string? reason = null, CancellationToken cancellationToken = default);

        // Subscription Plans Management
        Task<IReadOnlyList<SubscriptionPlanResponse>> GetPlansAsync(CancellationToken cancellationToken = default);
        Task<SubscriptionPlanResponse> GetPlanByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<SubscriptionPlanResponse> CreatePlanAsync(CreateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
        Task<SubscriptionPlanResponse> UpdatePlanAsync(Guid id, UpdateSubscriptionPlanRequest request, CancellationToken cancellationToken = default);
        Task TogglePlanStatusAsync(Guid id, bool isActive, CancellationToken cancellationToken = default);
        Task<RestaurantSubscriptionDetailsDto> GetRestaurantSubscriptionAsync(Guid restaurantId, CancellationToken cancellationToken = default);
        Task<RestaurantSubscriptionDetailsDto> AssignRestaurantPlanAsync(Guid restaurantId, AssignRestaurantPlanRequest request, CancellationToken cancellationToken = default);
        Task<PlanImpactSummaryResponse> GetPlanImpactSummaryAsync(Guid planId, IEnumerable<string> proposedModules, CancellationToken cancellationToken = default);
        Task<int> ApplyPlanChangesToAssignedRestaurantsAsync(Guid planId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<PublicPlanResponse>> GetPublicPlansAsync(CancellationToken cancellationToken = default);
    }
}
