using Tablo.Application.Common.Models;

namespace Tablo.Application.PlatformAdmin
{
    public class GetPlatformOrdersQuery : PagedRequest
    {
        public string? Status { get; set; }
        public string? PaymentStatus { get; set; }
    }
}
