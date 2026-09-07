using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.PlatformAdmin
{
    public interface IPlatformAdminService
    {
        Task<IEnumerable<PlatformRestaurantResponse>> GetRestaurantsAsync(CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> GetRestaurantByIdAsync(Guid id, CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> CreateRestaurantAsync(CreatePlatformRestaurantRequest request, CancellationToken cancellationToken = default);
        Task<PlatformRestaurantResponse> UpdateRestaurantAsync(Guid id, UpdatePlatformRestaurantRequest request, CancellationToken cancellationToken = default);
        Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<IEnumerable<PlatformOrderResponse>> GetPlatformOrdersAsync(CancellationToken cancellationToken = default);
    }
}
