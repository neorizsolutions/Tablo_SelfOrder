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
        Task<PlatformRestaurantResponse> UpdateRestaurantAsync(Guid id, UpdatePlatformRestaurantRequest request, CancellationToken cancellationToken = default);
        Task<PlatformDashboardSummary> GetDashboardSummaryAsync(CancellationToken cancellationToken = default);
        Task<Tablo.Application.Common.Models.PagedResponse<PlatformOrderResponse>> GetPlatformOrdersAsync(GetPlatformOrdersQuery query, CancellationToken cancellationToken = default);
        Task UpdateOwnerStatusAsync(Guid restaurantId, UpdateOwnerStatusRequest request, CancellationToken cancellationToken = default);
        Task UpdateRestaurantAccessStatusAsync(Guid restaurantId, Tablo.Domain.Enums.AccessStatus status, CancellationToken cancellationToken = default);
    }
}
