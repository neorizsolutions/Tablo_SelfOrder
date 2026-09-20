using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public class GetPlatformRestaurantsQuery : PagedRequest
    {
        public bool? IsActive { get; set; }
    }
}
