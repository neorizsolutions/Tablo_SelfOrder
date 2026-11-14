using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public class GetPlatformRestaurantsQuery : PagedRequest
    {
        public bool? IsActive { get; set; }
        public Tablo.Domain.Enums.AccessStatus? AccessStatus { get; set; }
        public string? ExpiryStatus { get; set; }
    }
}
