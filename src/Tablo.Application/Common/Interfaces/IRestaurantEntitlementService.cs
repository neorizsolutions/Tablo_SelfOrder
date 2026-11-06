using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.PlatformAdmin;
using Tablo.Domain.Enums;

namespace Tablo.Application.Common.Interfaces
{
    public interface IRestaurantEntitlementService
    {
        Task<bool> HasModuleAsync(Guid restaurantId, string moduleKey, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<string>> GetEnabledModulesAsync(Guid restaurantId, CancellationToken cancellationToken = default);
        Task SetRestaurantModulesAsync(Guid restaurantId, IEnumerable<string> moduleKeys, CancellationToken cancellationToken = default);
        Task AssignPlanAndOverridesAsync(Guid restaurantId, Guid? planId, DateTime? startUtc, DateTime? endUtc, IDictionary<string, ModuleOverrideState>? overrides, CancellationToken cancellationToken = default);
        Task<int> ApplyPlanChangesToAssignedRestaurantsAsync(Guid planId, CancellationToken cancellationToken = default);
        Task<PlanImpactSummaryResponse> GetPlanImpactSummaryAsync(Guid planId, IEnumerable<string> proposedModules, CancellationToken cancellationToken = default);
        Task<RestaurantSubscriptionDetailsDto> GetRestaurantSubscriptionDetailsAsync(Guid restaurantId, CancellationToken cancellationToken = default);
    }
}
