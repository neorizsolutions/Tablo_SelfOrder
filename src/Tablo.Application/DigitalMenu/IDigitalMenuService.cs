using System.Threading;
using System.Threading.Tasks;

namespace Tablo.Application.DigitalMenu
{
    public interface IDigitalMenuService
    {
        Task<PublicDigitalMenuResponse> GetPublicDigitalMenuAsync(string qrToken, CancellationToken cancellationToken = default);
    }
}

