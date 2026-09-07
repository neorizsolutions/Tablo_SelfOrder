using System.Threading;
using System.Threading.Tasks;
using Tablo.Application.Restaurants;

namespace Tablo.Application.Common.Interfaces
{
    public interface IRestaurantService
    {
        Task<RestaurantResponse> GetRestaurantProfileAsync(CancellationToken cancellationToken = default);
        Task<RestaurantResponse> UpdateRestaurantProfileAsync(UpdateRestaurantRequest request, CancellationToken cancellationToken = default);
        Task<RestaurantSettingsResponse> GetSettingsAsync(CancellationToken cancellationToken = default);
        Task<RestaurantSettingsResponse> UpdateSettingsAsync(UpdateRestaurantSettingsRequest request, CancellationToken cancellationToken = default);
    }
}
